using System.Collections.Generic;
using UnityEngine;

public class SimpleTwoHandScale : MonoBehaviour
{
    public float minScale = 0.5f;
    public float maxScale = 2f;

    Rigidbody rb;
    Vector3 baseScale;
    float baseDistance;

    List<Transform> hands = new List<Transform>();

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        baseScale = transform.localScale;
    }

    void Update()
    {
        if (hands.Count == 2)
        {
            float dist = Vector3.Distance(hands[0].position, hands[1].position);

            if (baseDistance == 0)
                baseDistance = dist;

            float scaleMultiplier = Mathf.Clamp(dist / baseDistance, minScale, maxScale);
            transform.localScale = baseScale * scaleMultiplier;
        }
    }

    // Call this when hand grabs
    public void OnHandGrab(Transform hand)
    {
        if (!hands.Contains(hand))
            hands.Add(hand);

        rb.isKinematic = true;  // freeze physics while grabbed
    }

    // Call this when hand releases
    public void OnHandRelease(Transform hand)
    {
        if (hands.Contains(hand))
            hands.Remove(hand);

        if (hands.Count == 0)
        {
            rb.isKinematic = false; // enable physics
            baseDistance = 0;
            baseScale = transform.localScale;
        }
    }
}
