using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Controls the 3D coach: idle animation, smile, head nod, hand gestures and simple lip sync.
/// The mouth opens and closes with the loudness of the voice being played.
/// Other scripts use Show(), Hide(), Speak(clip), StopSpeaking() and Nod().
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class CoachCharacter : MonoBehaviour
{
    [Header("Lip Sync")]
    [Tooltip("Higher = the mouth opens more for the same loudness.")]
    public float mouthSensitivity = 20f;
    [Tooltip("Sound quieter than this keeps the mouth closed.")]
    public float silenceLevel = 0.01f;
    [Range(0f, 1f)] public float maxMouthOpen = 1f;
    [Tooltip("How wide the mouth is when fully open. 1 = the model's normal size. Above 1.8 looks strange.")]
    [Range(0.5f, 2.2f)] public float mouthSize = 1.6f;
    public float mouthSpeed = 25f;

    [Header("Smile")]
    [Range(0f, 1f)] public float idleSmile = 0.35f;
    [Range(0f, 1f)] public float speakingSmile = 0.15f;

    [Header("Head Nod")]
    public float nodAngle = 8f;
    public float nodDuration = 0.7f;
    [Tooltip("Small head movement while speaking, in degrees.")]
    public float speakingHeadMovement = 2f;

    [Header("Hand Gestures")]
    [Tooltip("How much the arms move while speaking. 0 = off.")]
    [Range(0f, 1f)] public float gestureAmount = 1f;
    [Tooltip("How fast the hands move.")]
    public float gestureSpeed = 0.7f;
    [Tooltip("Turns the palms, in degrees.")]
    public float palmTurn = 0f;

    [Header("Test Only")]
    [Tooltip("In Play mode: component menu (three dots) > Test Speak.")]
    public AudioClip testClip;

    public bool IsSpeaking => streaming || (voice != null && voice.isPlaying);

    /// <summary>True only while sound is really playing.</summary>
    public bool IsHeard => voice != null && voice.isPlaying;

    /// <summary>How open the mouth is now, from 0 to 1.</summary>
    public float MouthOpenAmount { get; private set; }

    private struct FaceShape
    {
        public SkinnedMeshRenderer renderer;
        public int index;
        public float fullWeight; // glTF models use 1, FBX models use 100
    }

    private struct Arm
    {
        public Transform upper, fore, hand;
        public float side; // -1 = coach's left, 1 = coach's right
        public float seed; // makes the two hands move differently
    }

    private readonly List<Arm> arms = new List<Arm>();
    private float gestureWeight;

    private readonly List<FaceShape> mouthOpenShapes = new List<FaceShape>();
    private readonly List<FaceShape> smileShapes = new List<FaceShape>();
    private readonly float[] samples = new float[512];

    // A voice that is still arriving from the server
    private const int MaxVoiceSeconds = 45;
    private bool streaming;
    private bool streamComplete;
    private int streamLength; // samples received so far
    private AudioClip streamClip;

    private AudioSource voice;
    private Transform head;
    private float smileAmount;
    private float nodTime = -1f; // below 0 = not nodding

    void Awake()
    {
        voice = GetComponent<AudioSource>();
        voice.playOnAwake = false;
        voice.loop = false;

        foreach (SkinnedMeshRenderer smr in GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            AddShape(smr, "mouthOpen", mouthOpenShapes);
            AddShape(smr, "mouthSmile", smileShapes);
        }

        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "Head") { head = t; break; }
        }

        AddArm("Left", -1f, 3.1f);
        AddArm("Right", 1f, 47.7f);

        if (mouthOpenShapes.Count == 0) Debug.LogWarning("Coach: no 'mouthOpen' shape found, lip sync will not work.");
        if (head == null) Debug.LogWarning("Coach: no 'Head' bone found, nodding will not work.");
    }

    void OnEnable()
    {
        nodTime = -1f;
        gestureWeight = 0f;

        // Animation must run every frame: LateUpdate adds the nod and gestures on top of the animated pose
        Animation idle = GetComponentInChildren<Animation>(true);
        if (idle != null && idle.clip != null)
        {
            idle.cullingType = AnimationCullingType.AlwaysAnimate;
            idle.wrapMode = WrapMode.Loop;
            idle.Play();
        }
    }

    // ================= PUBLIC METHODS =================
    public void Show()
    {
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        StopSpeaking();
        gameObject.SetActive(false);
    }

    public void Speak(AudioClip clip)
    {
        if (clip == null) return;
        Show();
        StopSpeaking();
        voice.clip = clip;
        voice.Play();
    }

    public void StopSpeaking()
    {
        streaming = false;
        if (voice != null) voice.Stop();
        if (streamClip != null)
        {
            Destroy(streamClip);
            streamClip = null;
        }
    }

    /// <summary>Starts a voice that arrives in parts: BeginVoice, AddVoice (many times), EndVoice.</summary>
    public void BeginVoice(int sampleRate)
    {
        Show();
        StopSpeaking();
        streamClip = AudioClip.Create("Coach voice", sampleRate * MaxVoiceSeconds, 1, sampleRate, false);
        streamLength = 0;
        streamComplete = false;
        streaming = true;
        voice.clip = streamClip;
        voice.timeSamples = 0;
    }

    public void AddVoice(float[] part)
    {
        if (!streaming || part.Length == 0 || streamLength + part.Length > streamClip.samples) return;
        streamClip.SetData(part, streamLength);
        streamLength += part.Length;
    }

    public void EndVoice()
    {
        streamComplete = true;
    }

    void UpdateStream()
    {
        if (!streaming) return;

        int waiting = streamLength - voice.timeSamples; // received but not spoken yet
        if (voice.isPlaying)
        {
            if (streamComplete && waiting <= 0) StopSpeaking();
            // Slow internet: wait for more sound instead of playing silence
            else if (!streamComplete && waiting < streamClip.frequency / 10) voice.Pause();
        }
        else if (streamComplete ? waiting > 0 : waiting > streamClip.frequency * 0.4f) voice.Play();
        else if (streamComplete) StopSpeaking();
    }

    public void Nod()
    {
        nodTime = 0f;
    }

    // ================= ANIMATION =================
    void LateUpdate()
    {
        UpdateStream();
        UpdateMouth();
        UpdateSmile();
        UpdateHead();
        UpdateHands();
    }

    void UpdateMouth()
    {
        float target = 0f;
        if (voice.isPlaying)
        {
            voice.GetOutputData(samples, 0);
            float sum = 0f;
            foreach (float s in samples) sum += s * s;
            float loudness = Mathf.Sqrt(sum / samples.Length);

            if (loudness > silenceLevel)
                target = Mathf.Min((loudness - silenceLevel) * mouthSensitivity, maxMouthOpen);
        }

        MouthOpenAmount = Mathf.Lerp(MouthOpenAmount, target, 1f - Mathf.Exp(-mouthSpeed * Time.deltaTime));
        ApplyShapes(mouthOpenShapes, MouthOpenAmount * mouthSize);
    }

    void UpdateSmile()
    {
        smileAmount = Mathf.MoveTowards(smileAmount, IsSpeaking ? speakingSmile : idleSmile, Time.deltaTime);
        ApplyShapes(smileShapes, smileAmount);
    }

    void UpdateHead()
    {
        if (head == null) return;

        float angle = 0f;
        if (nodTime >= 0f)
        {
            nodTime += Time.deltaTime;
            if (nodTime >= nodDuration) nodTime = -1f;
            else angle += Mathf.Sin(nodTime / nodDuration * Mathf.PI) * nodAngle;
        }

        if (IsSpeaking)
            angle += Mathf.Sin(Time.time * 2.5f) * speakingHeadMovement;

        head.localRotation *= Quaternion.Euler(angle, 0f, 0f);
    }

    void UpdateHands()
    {
        gestureWeight = Mathf.MoveTowards(gestureWeight, IsSpeaking ? 1f : 0f, Time.deltaTime * 1.6f);
        if (gestureWeight <= 0f || gestureAmount <= 0f) return;

        float t = Time.time * gestureSpeed;
        foreach (Arm arm in arms)
        {
            // Smooth random movement, different for each hand
            float raise = Mathf.SmoothStep(0f, 1f, Mathf.PerlinNoise(t, arm.seed));
            float sweep = Mathf.PerlinNoise(arm.seed, t * 1.3f) - 0.5f;
            float wrist = Mathf.PerlinNoise(t * 1.7f, arm.seed + 9f) - 0.5f;
            float weight = Mathf.SmoothStep(0f, 1f, gestureWeight) * gestureAmount * Mathf.Lerp(0.55f, 1f, raise);

            Vector3 upperDirection = new Vector3(arm.side * 0.28f, -1f, 0.1f + 0.2f * raise);
            Vector3 foreDirection = new Vector3(arm.side * (0.15f + 0.6f * sweep), -0.15f + 0.65f * raise, 1f);

            Aim(arm.upper, arm.fore, upperDirection, weight);
            Aim(arm.fore, arm.hand, foreDirection, weight);

            Vector3 foreAxis = (arm.hand.position - arm.fore.position).normalized;
            Quaternion turn = Quaternion.AngleAxis(arm.side * palmTurn * weight, foreAxis);
            Quaternion bend = Quaternion.AngleAxis(wrist * 35f * weight, transform.right);
            arm.hand.rotation = bend * turn * arm.hand.rotation;
        }
    }

    // Turns a bone so that it points in a direction, seen from the coach
    void Aim(Transform bone, Transform child, Vector3 direction, float weight)
    {
        Quaternion full = Quaternion.FromToRotation(child.position - bone.position, transform.TransformDirection(direction));
        bone.rotation = Quaternion.Slerp(Quaternion.identity, full, weight) * bone.rotation;
    }

    void AddArm(string sideName, float side, float seed)
    {
        var arm = new Arm { side = side, seed = seed };
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name == sideName + "Arm") arm.upper = t;
            else if (t.name == sideName + "ForeArm") arm.fore = t;
            else if (t.name == sideName + "Hand") arm.hand = t;
        }

        if (arm.upper != null && arm.fore != null && arm.hand != null) arms.Add(arm);
        else Debug.LogWarning("Coach: " + sideName + " arm bones not found, that hand will not move.");
    }

    static void AddShape(SkinnedMeshRenderer smr, string shapeName, List<FaceShape> list)
    {
        if (smr.sharedMesh == null) return;
        int index = smr.sharedMesh.GetBlendShapeIndex(shapeName);
        if (index < 0) return;

        list.Add(new FaceShape
        {
            renderer = smr,
            index = index,
            fullWeight = smr.sharedMesh.GetBlendShapeFrameWeight(index, 0)
        });
    }

    static void ApplyShapes(List<FaceShape> shapes, float amount)
    {
        foreach (FaceShape s in shapes)
            s.renderer.SetBlendShapeWeight(s.index, amount * s.fullWeight);
    }

    [ContextMenu("Test Speak")]
    void TestSpeak()
    {
        if (!Application.isPlaying) { Debug.Log("Coach: press Play first."); return; }
        Speak(testClip);
        Nod();
    }
}
