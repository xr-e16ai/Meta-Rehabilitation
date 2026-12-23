using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

/// <summary>
/// Shows the coach when a stage is complete, and lets the patient talk with it.
/// Patient presses the talk button and speaks -> server -> coach answers by voice.
/// It only watches HandDistanceMeter and never changes the exercise.
/// The OpenAI key stays on the server. Never put it here.
/// </summary>
public class CoachVoice : MonoBehaviour
{
    [Header("References")]
    public HandDistanceMeter handDistanceMeter;
    public CoachCharacter coach;
    public Toggle talkButton;
    public TMP_Text talkLabel;

    [Header("Server")]
    [Tooltip("The Google Cloud address. It must start with https://")]
    public string serverUrl = "https://mr-rehab-coach-429408738160.asia-south1.run.app";
    [Tooltip("The hidden code (secret 'app-password' in Google Cloud). NOT the OpenAI key.")]
    public string appPassword = "";
    public int timeoutSeconds = 40;

    [Header("Microphone")]
    [Tooltip("Empty = the default microphone.")]
    public string microphoneName = "";
    [Tooltip("Sound louder than this counts as speech.")]
    public float speechLevel = 0.015f;
    [Tooltip("The question ends after this many seconds of silence.")]
    public float silenceSeconds = 1f;
    [Tooltip("Stop listening if nobody speaks for this long.")]
    public float waitForSpeechSeconds = 8f;
    public int maxQuestionSeconds = 25;

    private const int RecordRate = 16000;
    private const int VoiceRate = 24000; // the server sends 24 kHz, 16-bit, mono

    private enum State { Hidden, Busy, Speaking, Ready, Listening }
    private State state = State.Hidden;

    private CancellationTokenSource stageWork; // cancelled when the patient leaves the completed screen
    private string sessionId;
    private string sessionUser;
    private int stageKgf;
    private int squeezes;

    private AudioClip recording;
    private float listenStart;
    private float lastSpeech;
    private bool heardSpeech;
    private bool dangerReply; // the latest answer tells the patient to stop
    private readonly float[] micSamples = new float[1024];

    [Serializable] private class StageRequest { public int stageKgf; public int squeezesCompleted; }
    [Serializable] private class ServerReply { public string sessionId; public string reply; public string category; }

    void Awake()
    {
        if (talkButton != null) talkButton.onValueChanged.AddListener(OnTalkPressed);
        SetState(State.Hidden);
    }

    void OnDestroy()
    {
        Leave();
    }

    void Update()
    {
        bool completed = handDistanceMeter.IsCountCompleted();

        if (state == State.Hidden)
        {
            // The completed panel opens half a second after the last release. Wait for it.
            if (completed && CompletedPanelIsOpen()) StageCompleted();
            return;
        }

        // "Do Again", "Select other kgf" or "Home" was pressed
        if (!completed)
        {
            Leave();
            return;
        }

        if (state == State.Listening) UpdateListening();
        else if (state == State.Busy && coach.IsHeard) SetState(State.Speaking);
        else if (state == State.Speaking && !coach.IsSpeaking) SetState(State.Ready);
    }

    // ================= STAGE COMPLETE =================
    bool CompletedPanelIsOpen()
    {
        return IsOpen(handDistanceMeter.stage5CompletedPanel)
            || IsOpen(handDistanceMeter.stage10CompletedPanel)
            || IsOpen(handDistanceMeter.stage20CompletedPanel);
    }

    static bool IsOpen(GameObject panel) => panel != null && panel.activeInHierarchy;

    void StageCompleted()
    {
        int stage = handDistanceMeter.GetCurrentStage();
        stageKgf = stage == 1 ? 5 : stage == 2 ? 10 : 20;
        squeezes = handDistanceMeter.GetPressCount();

        // Never mix two patients in one conversation
        string user = PlayerPrefs.GetString("CurrentUser", "Unknown");
        if (user != sessionUser) sessionId = null;
        sessionUser = user;

        stageWork = new CancellationTokenSource();
        coach.Show();
        coach.Nod();
        Run(GreetAsync);
    }

    void Leave()
    {
        stageWork?.Cancel();
        stageWork = null;
        StopMicrophone();
        if (coach != null) coach.Hide();
        SetState(State.Hidden);
    }

    async Task GreetAsync(CancellationToken ct)
    {
        await SendStageAsync(ct);
        await PlayReplyAsync(ct);
    }

    async Task SendStageAsync(CancellationToken ct)
    {
        dangerReply = false;
        byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(
            new StageRequest { stageKgf = stageKgf, squeezesCompleted = squeezes }));

        if (sessionId != null)
        {
            Answer later = await SendAsync("POST", $"/api/sessions/{sessionId}/stage", body, "application/json", ct);
            if (later.code != 404)
            {
                later.ThrowIfFailed();
                return;
            }
            sessionId = null; // the server was restarted: start a new session below
        }

        Answer first = await SendAsync("POST", "/api/sessions", body, "application/json", ct);
        first.ThrowIfFailed();
        sessionId = first.Json().sessionId;
    }

    // Gives each part of the voice to the coach as soon as it arrives
    private class VoiceReceiver : DownloadHandlerScript
    {
        private readonly Action<float[]> onPart;
        private int leftover = -1; // first byte of a sample that was cut in two

        public VoiceReceiver(Action<float[]> onPart) : base(new byte[16 * 1024]) { this.onPart = onPart; }

        protected override bool ReceiveData(byte[] data, int length)
        {
            var samples = new float[(length + (leftover >= 0 ? 1 : 0)) / 2];
            int n = 0;
            for (int i = 0; i < length; i++)
            {
                if (leftover < 0) { leftover = data[i]; continue; }
                samples[n++] = (short)(leftover | (data[i] << 8)) / 32768f;
                leftover = -1;
            }
            onPart(samples);
            return true;
        }
    }

    // ================= SERVER =================
    private struct Answer
    {
        public long code;
        public byte[] data;
        public string error;

        public ServerReply Json() => JsonUtility.FromJson<ServerReply>(Encoding.UTF8.GetString(data));

        public void ThrowIfFailed()
        {
            if (code == 200 && string.IsNullOrEmpty(error)) return;
            string reason = code == 401 ? "the app password is wrong or empty"
                : code == 429 ? "the daily limit was reached"
                : code == 503 ? "the voice or the server is not ready"
                : error;
            throw new Exception($"{reason} (code {code})");
        }
    }

    async Task<Answer> SendAsync(string method, string path, byte[] body, string contentType, CancellationToken ct,
        DownloadHandler receiver = null)
    {
        using (var request = new UnityWebRequest(serverUrl.Trim().TrimEnd('/') + path, method))
        {
            request.timeout = timeoutSeconds;
            request.downloadHandler = receiver ?? new DownloadHandlerBuffer();
            request.SetRequestHeader("X-App-Password", appPassword.Trim());
            if (body != null)
            {
                request.uploadHandler = new UploadHandlerRaw(body);
                request.SetRequestHeader("Content-Type", contentType);
            }

            UnityWebRequestAsyncOperation work = request.SendWebRequest();
            while (!work.isDone)
            {
                if (ct.IsCancellationRequested) request.Abort();
                ct.ThrowIfCancellationRequested();
                await Task.Yield();
            }
            ct.ThrowIfCancellationRequested();
            return new Answer { code = request.responseCode, data = receiver == null ? request.downloadHandler.data : null, error = request.error };
        }
    }

    // ================= COACH SPEAKS =================
    async Task PlayReplyAsync(CancellationToken ct)
    {
        coach.BeginVoice(VoiceRate);
        var receiver = new VoiceReceiver(part =>
        {
            if (!ct.IsCancellationRequested) coach.AddVoice(part);
        });

        try
        {
            Answer voice = await SendAsync("GET", $"/api/sessions/{sessionId}/voice", null, null, ct, receiver);
            voice.ThrowIfFailed();
            coach.EndVoice();
        }
        catch
        {
            if (!ct.IsCancellationRequested) coach.StopSpeaking();
            throw;
        }
        SetState(State.Speaking);
    }

    // ================= PATIENT SPEAKS =================
    public void OnTalkPressed(bool isOn)
    {
        // Works like a push button: every press does one thing
        talkButton.SetIsOnWithoutNotify(false);

        if (state == State.Ready) StartListening();
        else if (state == State.Listening) FinishListening(true);
    }

    void StartListening()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
        {
            // The patient answers the headset's question, then presses the button again
            UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
            return;
        }
#endif
        recording = Microphone.devices.Length == 0 ? null
            : Microphone.Start(MicName, false, maxQuestionSeconds, RecordRate);
        if (recording == null)
        {
            Debug.LogError("Coach: no microphone found.");
            SetState(State.Ready, "No microphone");
            return;
        }

        heardSpeech = false;
        listenStart = lastSpeech = Time.unscaledTime;
        SetState(State.Listening);
        coach.Nod();
    }

    void UpdateListening()
    {
        int position = Microphone.GetPosition(MicName);
        if (position >= micSamples.Length)
        {
            recording.GetData(micSamples, position - micSamples.Length);
            float sum = 0f;
            foreach (float s in micSamples) sum += s * s;
            if (Mathf.Sqrt(sum / micSamples.Length) > speechLevel)
            {
                heardSpeech = true;
                lastSpeech = Time.unscaledTime;
            }
        }

        float now = Time.unscaledTime;
        if (!Microphone.IsRecording(MicName)) FinishListening(heardSpeech);            // time limit reached
        else if (heardSpeech && now - lastSpeech > silenceSeconds) FinishListening(true);
        else if (!heardSpeech && now - listenStart > waitForSpeechSeconds) FinishListening(false);
    }

    void FinishListening(bool send)
    {
        // When the time limit stops the microphone, the position goes back to 0
        int length = Microphone.IsRecording(MicName) ? Microphone.GetPosition(MicName) : recording.samples;
        byte[] wav = null;
        if (send && length > RecordRate / 4)
        {
            var samples = new float[length];
            recording.GetData(samples, 0);
            wav = ToWav(samples, recording.frequency);
        }
        StopMicrophone();

        if (wav == null) SetState(State.Ready);
        else Run(ct => AskAsync(wav, ct));
    }

    async Task AskAsync(byte[] wav, CancellationToken ct)
    {
        dangerReply = false;
        Answer answer = await SendAsync("POST", $"/api/sessions/{sessionId}/ask-voice", wav, "audio/wav", ct);
        if (answer.code == 404)
        {
            // The server was restarted: start a new session, then ask again
            sessionId = null;
            await SendStageAsync(ct);
            answer = await SendAsync("POST", $"/api/sessions/{sessionId}/ask-voice", wav, "audio/wav", ct);
        }
        answer.ThrowIfFailed();

        string category = answer.Json().category;
        dangerReply = category == "hand_problem" || category == "unwell";
        Debug.Log("Coach: answer type is " + category); // never log the patient's words
        await PlayReplyAsync(ct);
    }

    // ================= HELPERS =================
    string MicName => string.IsNullOrEmpty(microphoneName) ? null : microphoneName;

    void StopMicrophone()
    {
        if (recording == null) return;
        Microphone.End(MicName);
        Destroy(recording);
        recording = null;
    }

    async void Run(Func<CancellationToken, Task> work)
    {
        CancellationToken ct = stageWork.Token;
        SetState(State.Busy);
        try
        {
            await work(ct);
        }
        catch (Exception e)
        {
            if (ct.IsCancellationRequested) return; // the patient left this screen
            Debug.LogError("Coach: the coach cannot answer: " + e.Message);
            // If only the voice failed, a danger answer must still reach the patient
            SetState(State.Ready, dangerReply ? "STOP. Tell\ntherapist" : "Coach offline.\nAsk therapist");
        }
    }

    void SetState(State next, string label = null)
    {
        state = next;
        if (talkButton == null) return;

        talkButton.gameObject.SetActive(next != State.Hidden);
        talkButton.interactable = next == State.Ready || next == State.Listening;
        if (talkLabel != null)
            talkLabel.text = label
                ?? (next == State.Listening ? "Listening..."
                  : next == State.Busy ? "Thinking..."
                  : next == State.Speaking ? "Coach is\nspeaking"
                  : "Talk to\ncoach");
    }

    static byte[] ToWav(float[] samples, int rate)
    {
        using (var stream = new MemoryStream(44 + samples.Length * 2))
        using (var w = new BinaryWriter(stream))
        {
            w.Write(Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + samples.Length * 2);
            w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16);
            w.Write((short)1);      // PCM
            w.Write((short)1);      // mono
            w.Write(rate);
            w.Write(rate * 2);
            w.Write((short)2);
            w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data"));
            w.Write(samples.Length * 2);
            foreach (float s in samples)
                w.Write((short)(Mathf.Clamp(s, -1f, 1f) * short.MaxValue));
            w.Flush();
            return stream.ToArray();
        }
    }
}
