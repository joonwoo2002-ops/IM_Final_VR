using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.Events;

// Moves the player (XR Origin) to a target point, standing on it and facing its blue (Z) arrow.
// Call Go() from any UnityEvent, e.g. EntranceManager's On All Viewed, to send the player
// to the next area. Put the target on the floor where the player's feet should be.
public class TeleportPlayer : MonoBehaviour
{
    [Tooltip("Where the player's feet go. Its blue arrow is the way they will face")]
    public Transform target;

    [Tooltip("Seconds to wait before moving, so the player can read the last message")]
    public float delay = 2f;

    [Tooltip("Runs right after the move")]
    public UnityEvent onTeleported;

    bool busy;

    // In Play mode, the component's ⋮ menu has "Go" for testing without finishing the gallery
    [ContextMenu("Go")]
    public void Go()
    {
        if (busy) return;
        if (target == null)
        {
            Debug.LogWarning(name + ": TeleportPlayer has no target");
            return;
        }
        StartCoroutine(GoAfterDelay());
    }

    IEnumerator GoAfterDelay()
    {
        busy = true;
        if (delay > 0f) yield return new WaitForSeconds(delay);

        var origin = FindFirstObjectByType<XROrigin>();
        if (origin == null)
        {
            Debug.LogWarning(name + ": no XR Origin in the scene");
            busy = false;
            yield break;
        }

        origin.MoveCameraToWorldLocation(target.position + Vector3.up * origin.CameraInOriginSpaceHeight);
        origin.MatchOriginUpCameraForward(Vector3.up, target.forward);
        Debug.Log("[Teleport] player moved to " + target.name);
        onTeleported.Invoke();
        busy = false;
    }
}
