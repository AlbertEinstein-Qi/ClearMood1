using System;
using UnityEngine;
using UnityEngine.Events;

namespace ClearMood.STAI
{
    [DisallowMultipleComponent]
    public sealed class STAIQuestionnaireController : MonoBehaviour
    {
        public STAIQuestionBank questionBank;
        public STAIForm form = STAIForm.State20;
        public Transform playerCamera;
        public Font chineseSourceFont;
        [Range(1.5f, 3f)] public float viewingDistance = 2f;
        [Range(-0.3f, 1.5f)] public float verticalOffset = 0.2f;
        [SerializeField] private UnityEvent onCompleted = new UnityEvent();
        [SerializeField] private UnityEvent onCancelled = new UnityEvent();
        public UnityEvent OnCompleted => onCompleted;
        public UnityEvent OnCancelled => onCancelled;
        public bool IsRunning { get; private set; }
        public bool IsPaused { get; private set; }
        public bool IsCompleted { get; private set; }
        public string ResultPath => store != null ? store.ResultPath : "";
        public int StateScore => result != null ? result.stateScore : -1;
        public int CurrentItemIndex => currentIndex;

        public bool TryGetPanelPose(out Vector3 position, out Quaternion rotation)
        {
            position = view != null ? view.transform.position : Vector3.zero;
            rotation = view != null ? view.transform.rotation : Quaternion.identity;
            return view != null;
        }

        public void SetPanelWorldHeight(float height)
        {
            if (view == null || float.IsNaN(height) || float.IsInfinity(height)) return;
            Vector3 position = view.transform.position;
            position.y = height;
            view.transform.position = position;
        }
#if UNITY_EDITOR
        public string ValidationRecordDirectory { get; set; }
#endif

        private STAIQuestionnaireView view;
        private STAIItem[] items;
        private STAIResult result;
        private STAIRecordStore store;
        private int currentIndex = -1;
        private bool configError, storageError, completionSent;
        private string sessionId;
        private float precedingVAS1;
        private string precedingRatingInstrument = "";
        private string measurementPhase = "POST_VAS1";
        private string relatedCBTSessionId = "";
        private string pendingEvent, pendingItem;
        private int pendingResponse;

        public void BeginAfterVAS1(string anonymousSessionId, float vas1,
            string ratingInstrument = "VAS_1_100_LEGACY")
        {
            BeginAfterVAS(anonymousSessionId, vas1, "POST_VAS1", "", ratingInstrument);
        }

        public void BeginBaseline(string anonymousSessionId)
        {
            BeginAfterVAS(anonymousSessionId, -1f, "BASELINE_0", "", "");
        }

        public void BeginAfterVAS3(string anonymousSessionId, float vas3, string cbtSessionId = "",
            string ratingInstrument = "VAS_1_100_LEGACY")
        {
            BeginAfterVAS(anonymousSessionId, vas3, "POST_VAS3", cbtSessionId, ratingInstrument);
        }

        private void BeginAfterVAS(string anonymousSessionId, float vas, string phase,
            string cbtSessionId, string ratingInstrument)
        {
            if (!Application.isPlaying || !isActiveAndEnabled || IsCompleted) return;
            if (IsRunning) { ShowCurrent(); return; }
            sessionId = string.IsNullOrWhiteSpace(anonymousSessionId)
                ? Guid.NewGuid().ToString("N") : anonymousSessionId;
            precedingVAS1 = vas;
            precedingRatingInstrument = ratingInstrument ?? "";
            measurementPhase = phase;
            relatedCBTSessionId = cbtSessionId ?? "";
            configError = false;
            storageError = false;
            if (!BuildView()) return;
            view.Place(playerCamera, viewingDistance, verticalOffset);
            if (questionBank == null || questionBank.data == null ||
                !questionBank.data.Validate(form, out string report))
            {
                configError = true;
                view.ShowError("量表配置尚未就绪。请联系研究人员。");
                Debug.LogError("STAI question bank is missing or unverified. Import original wording and scoring key.", this);
                return;
            }

            items = questionBank.GetItems(form);
            result = new STAIResult
            {
                sessionId = sessionId, attemptId = Guid.NewGuid().ToString("N"),
                form = form.ToString(), instrumentVersion = questionBank.data.version,
                sourceReference = questionBank.data.sourceReference,
                startedUtc = STAISessionClock.Utc, startedSessionSeconds = STAISessionClock.Seconds,
                phase = measurementPhase,
                precedingVAS1 = measurementPhase == "POST_VAS1" ? precedingVAS1 : -1f,
                precedingVAS = precedingVAS1,
                precedingRatingInstrument = precedingRatingInstrument,
                precedingVASPhase = measurementPhase == "POST_VAS1" ? "T1"
                    : measurementPhase == "POST_VAS3" ? "T3" : "",
                relatedCBTSessionId = relatedCBTSessionId, missingCount = items.Length,
                answers = new STAIAnswer[items.Length]
            };
            for (int i = 0; i < items.Length; i++)
                result.answers[i] = new STAIAnswer
                {
                    itemId = items[i].id, scale = items[i].scale.ToString(),
                    order = i + 1, reverseScored = items[i].reverseScored
                };
            currentIndex = -1;
            IsRunning = true;
            IsPaused = false;
            completionSent = false;
            try
            {
#if UNITY_EDITOR
                store = new STAIRecordStore(result, ValidationRecordDirectory);
#else
                store = new STAIRecordStore(result);
#endif
            }
            catch (Exception exception)
            {
                Debug.LogError("STAI storage cannot be opened: " + exception.Message, this);
                configError = true;
                IsRunning = false;
                view.ShowError("记录暂时无法保存。请联系研究人员后重试。");
                return;
            }
            if (Save("started")) ShowCurrent();
        }

        private bool BuildView()
        {
            if (playerCamera == null && Camera.main != null) playerCamera = Camera.main.transform;
            if (playerCamera == null || playerCamera.GetComponent<Camera>() == null || chineseSourceFont == null)
            { Debug.LogError("STAI needs the XR camera and Chinese font.", this); return false; }
            if (view != null) return true;
            var root = new GameObject("STAI Questionnaire UI", typeof(RectTransform));
            root.transform.SetParent(transform, false);
            view = root.AddComponent<STAIQuestionnaireView>();
            view.Build(playerCamera.GetComponent<Camera>(), chineseSourceFont,
                SelectResponse, PreviousItem, NextItem, Pause, Resume, Cancel);
            return true;
        }

        private void ShowCurrent()
        {
            if (view == null || configError || storageError) return;
            string heading = form == STAIForm.State20 ? "当前感受问卷" : "感受问卷";
            if (currentIndex < 0)
                view.ShowInstructions(heading, questionBank.data.stateInstructions);
            else
            {
                STAIItem item = items[currentIndex];
                string[] labels = item.scale == STAIScale.State
                    ? questionBank.data.stateOptions : questionBank.data.traitOptions;
                int count = 0;
                foreach (STAIAnswer answer in result.answers) if (answer.rawResponse > 0) count++;
                view.ShowItem(heading, currentIndex, items.Length, item, labels,
                    result.answers[currentIndex].rawResponse, count);
            }
            view.SetPaused(IsPaused);
        }

        public void SelectResponse(int rawResponse)
        {
            if (!IsRunning || IsPaused || storageError || currentIndex < 0 ||
                rawResponse < 1 || rawResponse > 4) return;
            STAIAnswer answer = result.answers[currentIndex];
            if (answer.rawResponse == rawResponse) return;
            double now = STAISessionClock.Seconds;
            if (answer.rawResponse == 0)
            {
                answer.firstResponseUtc = STAISessionClock.Utc;
                answer.firstResponseSeconds = Math.Max(0, now - answer.firstPresentedSessionSeconds);
            }
            else answer.changeCount++;
            answer.rawResponse = rawResponse;
            answer.responseLabel = items[currentIndex].scale == STAIScale.State
                ? questionBank.data.stateOptions[rawResponse - 1] : questionBank.data.traitOptions[rawResponse - 1];
            answer.lastResponseUtc = STAISessionClock.Utc;
            answer.lastResponseSessionSeconds = now;
            if (Save("response_changed", answer.itemId, rawResponse)) ShowCurrent();
        }

        public void NextItem()
        {
            if (configError)
            {
                BeginAfterVAS(sessionId, precedingVAS1, measurementPhase, relatedCBTSessionId,
                    precedingRatingInstrument);
                return;
            }
            if (storageError)
            {
                if (Save(pendingEvent, pendingItem, pendingResponse))
                {
                    if (result.status == "completed") Finish();
                    else ShowCurrent();
                }
                return;
            }
            if (!IsRunning || IsPaused) return;
            if (currentIndex >= 0 && result.answers[currentIndex].rawResponse == 0) return;
            if (currentIndex + 1 >= items.Length)
            {
                if (!result.CalculateScores()) return;
                result.status = "completed";
                result.endedUtc = STAISessionClock.Utc;
                result.endedSessionSeconds = STAISessionClock.Seconds;
                result.polarElapsedSeconds =
                    global::VASPolarBridgeLogger.GetPolarElapsedSeconds(result.endedUtc);
                if (Save("completed")) Finish();
                return;
            }
            currentIndex++;
            STAIAnswer nextAnswer = result.answers[currentIndex];
            if (nextAnswer.firstPresentedSessionSeconds < 0)
            {
                nextAnswer.firstPresentedSessionSeconds = STAISessionClock.Seconds;
                nextAnswer.firstPresentedUtc = STAISessionClock.Utc;
            }
            if (Save("item_presented", nextAnswer.itemId)) ShowCurrent();
        }

        public void PreviousItem()
        {
            if (!IsRunning || IsPaused || storageError || currentIndex <= 0) return;
            currentIndex--;
            if (Save("item_revisited", items[currentIndex].id)) ShowCurrent();
        }

        public void Pause()
        {
            if (!IsRunning || IsPaused || storageError) return;
            IsPaused = true;
            result.status = "paused";
            if (Save("paused")) view.SetPaused(true);
        }

        public void Resume()
        {
            if (!IsRunning || !IsPaused || storageError) return;
            IsPaused = false;
            result.status = "in_progress";
            if (Save("resumed")) ShowCurrent();
        }

        public void Cancel()
        {
            bool active = IsRunning || configError;
            if (IsRunning && result != null)
            {
                result.status = "cancelled";
                result.endedUtc = STAISessionClock.Utc;
                result.endedSessionSeconds = STAISessionClock.Seconds;
                Save("cancelled");
            }
            IsRunning = false;
            IsPaused = false;
            configError = false;
            if (view != null) view.Hide();
            if (active) onCancelled.Invoke();
        }

        private bool Save(string eventType, string itemId = "", int response = 0)
        {
            result.CalculateScores();
            // Partial records expose item scores but never a valid scale total.
            if (result.status != "completed")
            { result.hasValidScores = false; result.stateScore = -1; result.traitScore = -1; }
            try
            {
                store.Save(eventType, itemId, response);
                storageError = false;
                return true;
            }
            catch (Exception exception)
            {
                storageError = true;
                pendingEvent = eventType;
                pendingItem = itemId;
                pendingResponse = response;
                Debug.LogError("STAI save failed: " + exception.Message, this);
                view.ShowError("记录暂时无法保存。请联系研究人员后重试。");
                return false;
            }
        }

        private void Finish()
        {
            IsRunning = false;
            IsPaused = false;
            IsCompleted = true;
            view.Hide();
            if (completionSent) return;
            completionSent = true;
            Debug.Log("STAI saved: " + ResultPath, this);
            onCompleted.Invoke();
        }

        private void OnApplicationPause(bool paused) { if (paused) Pause(); }
        private void OnDisable() { Cancel(); }
        private void OnApplicationQuit() { Cancel(); }
    }
}
