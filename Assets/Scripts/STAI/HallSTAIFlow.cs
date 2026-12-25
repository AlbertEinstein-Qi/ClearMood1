using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;

namespace ClearMood.STAI
{
    [DisallowMultipleComponent]
    public sealed class HallSTAIFlow : MonoBehaviour
    {
        public STAIQuestionnaireController questionnaire;
        public Transform hallSpawn;
        public string classroomScenePath = "Assets/Space2.unity";
        public bool startOnPlay = true;
        [Tooltip("Stable hall questionnaire center in world coordinates, not an XR camera offset.")]
        public float panelWorldHeight = 2.5f;
        [Min(0f)] public float trackingSettleSeconds = 0.5f;
        private ExamQuestionController experiment;
        private STAIQuestionnaireView outcome;
        private Coroutine initialization;
        private bool departed;
        private TeleportationProvider[] providers;
        private bool[] providerStates;

        private void Awake()
        {
            if (Application.isPlaying) SuspendClassroom();
        }

        private void Start()
        {
            if (startOnPlay) initialization = StartCoroutine(Initialize());
        }

        private IEnumerator Initialize()
        {
            var scene = SceneManager.GetSceneByPath(classroomScenePath);
            if (!scene.isLoaded)
            {
                if (!Application.CanStreamedLevelBeLoaded(classroomScenePath))
                {
                    Debug.LogError("Hall STAI requires Space2 enabled in Build Settings.", this);
                    yield break;
                }
                yield return SceneManager.LoadSceneAsync(classroomScenePath, LoadSceneMode.Additive);
            }
            SuspendClassroom();
            yield return null;
            if (trackingSettleSeconds > 0f) yield return new WaitForSecondsRealtime(trackingSettleSeconds);
            SuspendClassroom();
            if (experiment == null || experiment.xrOrigin == null || experiment.playerCamera == null ||
                experiment.teleportAnchorMinus1 == null || questionnaire == null || hallSpawn == null)
            {
                Debug.LogError("Hall STAI needs the existing XR player, Teleport Anchor -1, questionnaire and hall spawn.", this);
                yield break;
            }
            questionnaire.playerCamera = experiment.playerCamera;
            if (!XRFloorRigSetup.Apply(experiment.xrOrigin.GetComponent<Unity.XR.CoreUtils.XROrigin>()))
            {
                Debug.LogError("Hall needs an XR Origin with a separate Camera Offset.", this);
                yield break;
            }
            yield return null;
            questionnaire.OnCompleted.AddListener(ShowDeparture);
            questionnaire.OnCancelled.AddListener(ShowRestart);
            providers = FindObjectsOfType<TeleportationProvider>(true);
            providerStates = new bool[providers.Length];
            for (int i = 0; i < providers.Length; i++)
            {
                providerStates[i] = providers[i].enabled;
                providers[i].enabled = false;
            }
            MovePlayer(hallSpawn);
            Begin();
            initialization = null;
        }

        private void SuspendClassroom()
        {
            if (experiment == null) experiment = FindObjectOfType<ExamQuestionController>(true);
            if (experiment == null) return;
            experiment.enabled = false;
            Hide(experiment.menuCanvas);
            Hide(experiment.examCanvas);
            Hide(experiment.wrongAnswerCanvas);
            Hide(experiment.vasCanvas);
        }

        private static void Hide(Canvas canvas) { if (canvas != null) canvas.gameObject.SetActive(false); }

        [ContextMenu("Start or Restart Hall STAI-0")]
        public void Begin()
        {
            if (!Application.isPlaying || !isActiveAndEnabled || departed || experiment == null || questionnaire == null) return;
            if (questionnaire.IsCompleted) { ShowDeparture(); return; }
            if (outcome != null) outcome.Hide();
            questionnaire.BeginBaseline(experiment.ExperimentSessionId);
            questionnaire.SetPanelWorldHeight(panelWorldHeight);
        }

        private void ShowDeparture()
        {
            ShowOutcome("问卷已提交", "本次填写已保存。", "前往教室", GoToClassroom);
        }

        private void ShowRestart()
        {
            if (isActiveAndEnabled && !departed)
                ShowOutcome("填写已退出", "已保留本次作答记录。", "重新填写", Begin);
        }

        private void ShowOutcome(string heading, string message, string label, System.Action action)
        {
            if (outcome == null)
            {
                var root = new GameObject("Hall STAI Result UI", typeof(RectTransform));
                root.transform.SetParent(transform, false);
                outcome = root.AddComponent<STAIQuestionnaireView>();
                outcome.Build(questionnaire.playerCamera.GetComponent<Camera>(), questionnaire.chineseSourceFont,
                    value => {}, () => {}, () => {}, () => {}, () => {}, () => outcome.Hide());
            }
            outcome.Place(questionnaire.playerCamera, questionnaire.viewingDistance, questionnaire.verticalOffset);
            if (questionnaire.TryGetPanelPose(out Vector3 panelPosition, out Quaternion panelRotation))
                outcome.transform.SetPositionAndRotation(panelPosition, panelRotation);
            outcome.ShowAction(heading, message, label, action);
        }

        public void GoToClassroom()
        {
            if (!isActiveAndEnabled || departed || questionnaire == null || !questionnaire.IsCompleted ||
                experiment == null || experiment.teleportAnchorMinus1 == null) return;
            MovePlayer(experiment.teleportAnchorMinus1);
            departed = true;
            if (outcome != null) outcome.Hide();
            RestoreTeleport();
            experiment.ResumeAfterHall();
        }

        private void MovePlayer(Transform target)
        {
            var origin = experiment.xrOrigin;
            var camera = experiment.playerCamera;
            var character = origin.GetComponent<CharacterController>();
            bool wasEnabled = character != null && character.enabled;
            if (wasEnabled) character.enabled = false;
            try
            {
                origin.Rotate(Vector3.up, Mathf.DeltaAngle(camera.eulerAngles.y, target.eulerAngles.y), Space.World);
                Vector3 offset = camera.position - origin.position;
                origin.position = target.position - new Vector3(offset.x, 0f, offset.z);
            }
            finally { if (wasEnabled && character != null) character.enabled = true; }
        }

        private void RestoreTeleport()
        {
            if (providers == null) return;
            for (int i = 0; i < providers.Length; i++) if (providers[i] != null) providers[i].enabled = providerStates[i];
            providers = null;
        }

        private void OnDisable()
        {
            if (initialization != null) StopCoroutine(initialization);
            if (questionnaire != null)
            {
                questionnaire.OnCompleted.RemoveListener(ShowDeparture);
                questionnaire.OnCancelled.RemoveListener(ShowRestart);
                questionnaire.Cancel();
            }
            if (outcome != null) outcome.Hide();
            RestoreTeleport();
        }
    }
}
