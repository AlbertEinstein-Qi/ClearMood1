using System;
using UnityEngine;
using UnityEngine.Events;

namespace ClearMood.CBT
{
    [DisallowMultipleComponent]
    public sealed class CBTAnxietyVASController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform playerCamera;
        [SerializeField] private Font sourceFont;
        [SerializeField] private CBTSessionController cbtController;

        [Header("Presentation")]
        [SerializeField, Min(1.5f)] private float viewingDistance = 2.1f;
        [SerializeField] private float heightOffset;

        [Header("Flow events")]
        [SerializeField] private UnityEvent onPreCompleted = new UnityEvent();
        [SerializeField] private UnityEvent onPostCompleted = new UnityEvent();
        [SerializeField] private UnityEvent onCancelled = new UnityEvent();

        public float PreCBTAnxietyVAS { get; private set; } = -1f;
        public float PostCBTAnxietyVAS { get; private set; } = -1f;
        public CBTAnxietyVASPhase CurrentPhase { get; private set; } =
            CBTAnxietyVASPhase.None;
        public bool IsShowing => CurrentPhase != CBTAnxietyVASPhase.None;
        public string AnonymousSessionId { get; private set; }
        public string CurrentLogPath => logger != null ? logger.FilePath : string.Empty;
        public UnityEvent OnPreCompleted => onPreCompleted;
        public UnityEvent OnPostCompleted => onPostCompleted;
        public UnityEvent OnCancelled => onCancelled;

        private CBTAnxietyVASView view;
        private CBTAnxietyVASLogger logger;
        private string requestedSessionId;
        private double shownAtMonotonicSeconds;
        private bool preCompleted;
        private bool postCompleted;

        [ContextMenu("Show Pre-CBT Anxiety VAS")]
        public void ShowPreCBT()
        {
            if (!CanShow() || preCompleted) return;
            EnsureSession();
            if (view == null && !BuildView()) return;

            CurrentPhase = CBTAnxietyVASPhase.PreCBT;
            shownAtMonotonicSeconds = SessionMonotonicSeconds;
            view.Show(playerCamera, viewingDistance, heightOffset);
            Log("vas_shown", CurrentPhase, -1f, "awaiting_response", -1d);
        }

        [ContextMenu("Show Post-CBT Anxiety VAS")]
        public void ShowPostCBT()
        {
            if (!CanShow() || postCompleted) return;
            EnsureSession();
            if (view == null && !BuildView()) return;

            CurrentPhase = CBTAnxietyVASPhase.PostCBT;
            shownAtMonotonicSeconds = SessionMonotonicSeconds;
            view.Show(playerCamera, viewingDistance, heightOffset);
            Log("vas_shown", CurrentPhase, -1f, "awaiting_response", -1d);
        }

        public void ConfirmCurrentVAS()
        {
            if (!IsShowing || view == null || !view.HasResponse) return;

            view.SetInteractable(false);
            CBTAnxietyVASPhase completedPhase = CurrentPhase;
            int value = Mathf.RoundToInt(view.Value);
            double responseTime = Math.Max(
                0d,
                SessionMonotonicSeconds - shownAtMonotonicSeconds);

            if (!global::VASPolarBridgeLogger.RecordFourPoint(
                completedPhase == CBTAnxietyVASPhase.PreCBT ? "T2" : "T3",
                value, AnonymousSessionId, responseTime))
            {
                view.ShowSaveError();
                return;
            }

            if (completedPhase == CBTAnxietyVASPhase.PreCBT)
            {
                PreCBTAnxietyVAS = value;
                preCompleted = true;
            }
            else
            {
                PostCBTAnxietyVAS = value;
                postCompleted = true;
            }

            Log(
                "vas_confirmed",
                completedPhase,
                value,
                "confirmed",
                responseTime);
            CurrentPhase = CBTAnxietyVASPhase.None;
            view.Hide();

            if (completedPhase == CBTAnxietyVASPhase.PreCBT)
                onPreCompleted.Invoke();
            else
                onPostCompleted.Invoke();
        }

        public void CancelCurrentVAS()
        {
            CancelInternal("user_cancelled", true);
        }

        public void SetAnonymousSessionId(string anonymousSessionId)
        {
            if (IsShowing || preCompleted ||
                (cbtController != null && cbtController.IsRunning))
            {
                throw new InvalidOperationException(
                    "The CBT VAS session ID cannot change after the sequence begins.");
            }

            requestedSessionId = string.IsNullOrWhiteSpace(anonymousSessionId)
                ? string.Empty
                : anonymousSessionId.Trim();
        }

        public void ResetSequence()
        {
            if (cbtController != null && cbtController.IsRunning)
            {
                Debug.LogWarning("Cancel the running CBT session before resetting CBT VAS.", this);
                return;
            }

            CancelInternal("sequence_reset", false);
            PreCBTAnxietyVAS = -1f;
            PostCBTAnxietyVAS = -1f;
            CurrentPhase = CBTAnxietyVASPhase.None;
            AnonymousSessionId = string.Empty;
            logger = null;
            preCompleted = false;
            postCompleted = false;
        }

        private bool CanShow()
        {
            if (!Application.isPlaying || !isActiveAndEnabled || IsShowing)
                return false;
            if (!ValidateReferences())
                return false;
            return true;
        }

        private bool ValidateReferences()
        {
            if (playerCamera == null && Camera.main != null)
                playerCamera = Camera.main.transform;
            if (playerCamera != null && sourceFont != null && cbtController != null)
                return true;

            Debug.LogError(
                "CBT anxiety VAS requires Player Camera, Source Font and CBT Session Controller.",
                this);
            return false;
        }

        private void EnsureSession()
        {
            if (string.IsNullOrWhiteSpace(AnonymousSessionId))
            {
                string controllerSessionId = cbtController != null
                    ? cbtController.AnonymousSessionId
                    : string.Empty;
                AnonymousSessionId = !string.IsNullOrWhiteSpace(requestedSessionId)
                    ? requestedSessionId
                    : !string.IsNullOrWhiteSpace(controllerSessionId)
                        ? controllerSessionId
                        : Guid.NewGuid().ToString("N");
            }

            if (cbtController != null && !cbtController.IsRunning)
                cbtController.SetAnonymousSessionId(AnonymousSessionId);

            if (logger != null) return;
            try
            {
                logger = new CBTAnxietyVASLogger(AnonymousSessionId);
            }
            catch (Exception exception)
            {
                Debug.LogError("CBT anxiety VAS logging could not start: " + exception.Message, this);
            }
        }

        private bool BuildView()
        {
            GameObject viewObject = new GameObject("CBT Anxiety VAS UI");
            viewObject.transform.SetParent(transform, false);
            view = viewObject.AddComponent<CBTAnxietyVASView>();
            if (view.Build(
                playerCamera,
                sourceFont,
                viewingDistance,
                heightOffset,
                ConfirmCurrentVAS))
            {
                return true;
            }

            Destroy(viewObject);
            view = null;
            return false;
        }

        private void CancelInternal(string reason, bool invokeEvent)
        {
            if (!IsShowing) return;
            CBTAnxietyVASPhase cancelledPhase = CurrentPhase;
            double responseTime = logger != null
                ? Math.Max(0d, logger.MonotonicSeconds - shownAtMonotonicSeconds)
                : Math.Max(
                    0d,
                    Time.realtimeSinceStartupAsDouble - shownAtMonotonicSeconds);
            Log("vas_cancelled", cancelledPhase, -1f, reason, responseTime);
            CurrentPhase = CBTAnxietyVASPhase.None;
            if (view != null) view.Hide();
            if (invokeEvent) onCancelled.Invoke();
        }

        private double SessionMonotonicSeconds =>
            logger != null ? logger.MonotonicSeconds : Time.realtimeSinceStartupAsDouble;

        private void Log(
            string eventType,
            CBTAnxietyVASPhase phase,
            float score,
            string responseStatus,
            double responseTimeSeconds)
        {
            if (logger == null) return;
            logger.Log(eventType, phase, score, responseStatus, responseTimeSeconds);
        }

        private void OnDisable()
        {
            CancelInternal("component_disabled", false);
        }

        private void OnApplicationQuit()
        {
            CancelInternal("application_quit", false);
        }

        private void OnValidate()
        {
            viewingDistance = Mathf.Max(1.5f, viewingDistance);
        }
    }
}
