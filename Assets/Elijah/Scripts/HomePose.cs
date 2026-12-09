using UnityEngine;

namespace ElijahPrinting
{
    // Remembers where an object started, so Retry can put it back.
    public class HomePose
    {
        readonly Transform target;
        readonly Transform parent;
        readonly Vector3 position;
        readonly Quaternion rotation;

        public HomePose(Transform t)
        {
            target = t;
            parent = t.parent;
            position = t.localPosition;
            rotation = t.localRotation;
        }

        public void Restore()
        {
            if (target == null) return;
            target.SetParent(parent, false);
            target.localPosition = position;
            target.localRotation = rotation;

            var rb = target.GetComponent<Rigidbody>();
            if (rb != null && !rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }
    }
}
