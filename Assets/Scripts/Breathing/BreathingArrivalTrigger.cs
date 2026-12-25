using System.Collections;
using UnityEngine;

namespace ClearMood.Breathing
{
    [DisallowMultipleComponent, RequireComponent(typeof(PacedBreathingGuide))]
    public sealed class BreathingArrivalTrigger : MonoBehaviour
    {
        [SerializeField] private Transform destinationAnchor;
        [SerializeField] private Transform xrOrigin;
        [SerializeField] private Transform playerCamera;
        [SerializeField, Min(0.1f)] private float arrivalRadius = 1.5f;
        [SerializeField, Min(0.1f)] private float floorTolerance = 0.75f;

        private PacedBreathingGuide guide;
        private Coroutine arrivalCheck;
        private bool hasStarted;

        private void OnEnable()
        {
            guide = GetComponent<PacedBreathingGuide>();
            if (!hasStarted)
                arrivalCheck = StartCoroutine(WatchArrival());
        }

        private IEnumerator WatchArrival()
        {
            // Let the scene's camera and XR components finish their startup first.
            yield return null;
            if (playerCamera == null && Camera.main != null) playerCamera = Camera.main.transform;
            if (destinationAnchor == null || xrOrigin == null || playerCamera == null)
            {
                Debug.LogError("Assign Destination Anchor, XR Origin and Player Camera to BreathingArrivalTrigger.", this);
                arrivalCheck = null;
                yield break;
            }
            var interval = new WaitForSecondsRealtime(0.1f);
            while (!hasStarted)
            {
                Vector3 delta = playerCamera.position - destinationAnchor.position;
                delta.y = 0f;
                bool arrived = delta.sqrMagnitude <= arrivalRadius * arrivalRadius
                    && Mathf.Abs(xrOrigin.position.y - destinationAnchor.position.y) <= floorTolerance;
                if (arrived)
                {
                    guide.StartSession();
                    if (guide.IsRunning)
                    {
                        hasStarted = true;
                        arrivalCheck = null;
                        yield break;
                    }
                }
                yield return interval;
            }
        }

        private void OnDisable()
        {
            if (arrivalCheck != null) StopCoroutine(arrivalCheck);
            arrivalCheck = null;
            if (guide != null) guide.StopSession();
        }
    }
}
