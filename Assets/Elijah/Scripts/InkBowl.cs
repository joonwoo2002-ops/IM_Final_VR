using System.Collections;
using UnityEngine;

namespace ElijahPrinting
{
    // Put on the ink bowl, next to a trigger collider over the ink.
    // Dipping the ink ball's tip in it refills the ball.
    public class InkBowl : MonoBehaviour
    {
        [Tooltip("How much ink one dip adds to the ball (1 = full)")]
        [Range(0f, 1f)] public float refillAmount = 1f;

        public AudioClip dipClip;
        [Range(0f, 1f)] public float volume = 1f;

        [Tooltip("(Optional) The ink's surface. It ripples a little when the brush dips in")]
        public Transform inkSurface;
        public float rippleTime = 0.6f;

        Vector3 surfaceScale;
        Coroutine ripple;

        void Awake()
        {
            if (inkSurface != null) surfaceScale = inkSurface.localScale;
        }

        void Reset()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        // Called by the ink ball when it refills here
        public void Dipped()
        {
            if (dipClip != null) AudioSource.PlayClipAtPoint(dipClip, transform.position, volume);
            if (inkSurface == null || !isActiveAndEnabled) return;
            if (ripple != null) StopCoroutine(ripple);
            ripple = StartCoroutine(Ripple());
        }

        // The surface wobbles wider and narrower a few times, then settles
        IEnumerator Ripple()
        {
            float t = 0f;
            while (t < rippleTime)
            {
                t += Time.deltaTime;
                float k = t / rippleTime;
                float w = Mathf.Sin(k * Mathf.PI * 6f) * 0.04f * (1f - k);
                inkSurface.localScale = new Vector3(surfaceScale.x * (1f + w), surfaceScale.y, surfaceScale.z * (1f - w));
                yield return null;
            }
            inkSurface.localScale = surfaceScale;
            ripple = null;
        }
    }
}
