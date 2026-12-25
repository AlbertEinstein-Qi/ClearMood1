using ClearMood.CBT;
using UnityEngine;
using UnityEngine.Events;

namespace ClearMood.STAI
{
    [DisallowMultipleComponent]
    public sealed class PostCBTSTAIFlow : MonoBehaviour
    {
        public CBTAnxietyVASController vasController;
        public ExamQuestionController experiment;
        public STAIQuestionnaireController questionnaire;
        [SerializeField] private UnityEvent onCompleted = new UnityEvent();
        [SerializeField] private UnityEvent onCancelled = new UnityEvent();
        public UnityEvent OnCompleted => onCompleted;
        public UnityEvent OnCancelled => onCancelled;

        private STAIQuestionnaireView outcome;
        private bool completionSent;

        private void OnEnable()
        {
            if (!Application.isPlaying || vasController == null || questionnaire == null) return;
            vasController.OnPostCompleted.AddListener(BeginAfterVAS3);
            questionnaire.OnCompleted.AddListener(Complete);
            questionnaire.OnCancelled.AddListener(Cancelled);
            // Catch a VAS confirmation that happened while this flow was disabled.
            if (vasController.PostCBTAnxietyVAS >= 0f) BeginAfterVAS3();
        }

        [ContextMenu("Start or Restart STAI After Confirmed VAS3")]
        public void BeginAfterVAS3()
        {
            if (!Application.isPlaying || !isActiveAndEnabled || vasController == null || questionnaire == null)
                return;
            if (vasController.PostCBTAnxietyVAS < 0f) return;
            if (questionnaire.IsCompleted) return;
            if (outcome != null) outcome.Hide();
            string sessionId = experiment != null ? experiment.ExperimentSessionId : vasController.AnonymousSessionId;
            questionnaire.BeginAfterVAS3(sessionId, vasController.PostCBTAnxietyVAS,
                vasController.AnonymousSessionId, FourPointAnxietyOptions.InstrumentVersion);
        }

        private void Complete()
        {
            if (questionnaire == null || !questionnaire.IsCompleted || completionSent) return;
            completionSent = true;
            ShowCompletion();
            onCompleted.Invoke();
        }

        private void ShowCompletion()
        {
            Transform cameraTransform = questionnaire.playerCamera;
            Camera camera = cameraTransform != null ? cameraTransform.GetComponent<Camera>() : null;
            if (camera == null || questionnaire.chineseSourceFont == null)
            {
                Debug.LogError("STAI-post completion UI requires the questionnaire camera and Chinese font.", this);
                return;
            }
            if (outcome == null)
            {
                var root = new GameObject("STAI-post Task Completion UI", typeof(RectTransform));
                root.transform.SetParent(transform, false);
                outcome = root.AddComponent<STAIQuestionnaireView>();
                outcome.Build(camera, questionnaire.chineseSourceFont,
                    value => {}, () => {}, () => {}, () => {}, () => {}, HideCompletion);
            }
            outcome.Place(cameraTransform, questionnaire.viewingDistance, questionnaire.verticalOffset);
            if (questionnaire.TryGetPanelPose(out Vector3 position, out Quaternion rotation))
                outcome.transform.SetPositionAndRotation(position, rotation);
            outcome.ShowAction("任务完成", "恭喜你！完成了所有的任务！", "完成", HideCompletion);
        }

        private void HideCompletion()
        {
            if (outcome != null) outcome.Hide();
        }

        private void Cancelled()
        {
            HideCompletion();
            onCancelled.Invoke();
        }

        private void OnDisable()
        {
            HideCompletion();
            if (vasController != null) vasController.OnPostCompleted.RemoveListener(BeginAfterVAS3);
            if (questionnaire == null) return;
            questionnaire.OnCompleted.RemoveListener(Complete);
            questionnaire.OnCancelled.RemoveListener(Cancelled);
            if (Application.isPlaying) questionnaire.Cancel();
        }
    }
}
