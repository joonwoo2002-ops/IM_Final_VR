using UnityEngine;

namespace ElijahPrinting
{
    // Put on a child of the ink ball, with a small trigger collider where the ink is.
    // Only this tip inks type or dips into the bowl; the rest of the ball does nothing.
    [RequireComponent(typeof(Collider))]
    public class InkBallTip : MonoBehaviour
    {
        InkBall ball;

        void Awake()
        {
            ball = GetComponentInParent<InkBall>();
            GetComponent<Collider>().isTrigger = true;
            if (ball == null) Debug.LogWarning(name + ": InkBallTip needs an InkBall on a parent object");
        }

        void OnTriggerEnter(Collider other)
        {
            if (ball == null) return;

            var bowl = other.GetComponentInParent<InkBowl>();
            if (bowl != null)
            {
                ball.Refill(bowl);
                return;
            }

            var piece = other.GetComponentInParent<TypePiece>();
            if (piece != null) ball.TryDab(piece);
        }
    }
}
