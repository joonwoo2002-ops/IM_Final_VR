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

        void Reset()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }
    }
}
