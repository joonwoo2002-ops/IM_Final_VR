using UnityEngine;

namespace ElijahPrinting
{
    // Background music for the printing hall. Fades in while the player is within
    // Radius of this object (measured on the floor), and fades out when they leave.
    [RequireComponent(typeof(AudioSource))]
    public class WorkshopMusic : MonoBehaviour
    {
        public AudioClip music;
        [Range(0f, 1f)] public float volume = 0.35f;
        [Tooltip("Meters from this object, on the floor, where the music plays")]
        public float radius = 8f;
        [Tooltip("Seconds to fade in or out")]
        public float fadeTime = 2.5f;

        AudioSource source;
        Transform head;

        void Awake()
        {
            source = GetComponent<AudioSource>();
            source.clip = music;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f; // heard the same everywhere inside the radius
            source.volume = 0f;
        }

        void Update()
        {
            if (music == null) return;
            if (head == null)
            {
                var cam = Camera.main;
                if (cam == null) return;
                head = cam.transform;
            }

            Vector3 d = head.position - transform.position;
            d.y = 0f;
            float target = d.magnitude <= radius ? volume : 0f;
            float step = fadeTime > 0f ? volume * Time.deltaTime / fadeTime : 1f;
            source.volume = Mathf.MoveTowards(source.volume, target, step);

            if (source.volume > 0f && !source.isPlaying) source.Play();
            else if (source.volume <= 0f && source.isPlaying) source.Pause();
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.9f, 0.6f, 0.2f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
