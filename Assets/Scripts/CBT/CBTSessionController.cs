using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace ClearMood.CBT
{
    [DisallowMultipleComponent, RequireComponent(typeof(AudioSource))]
    public sealed class CBTSessionController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CBTSessionConfig config;
        [SerializeField] private Transform playerCamera;
        [SerializeField] private Font sourceFont;

        [Header("Presentation")]
        [SerializeField] private CBTExperimentMode experimentMode = CBTExperimentMode.Fixed;
        [SerializeField] private CBTSupportLevel fixedSupportLevel = CBTSupportLevel.Standard;
        [SerializeField, Min(1.5f)] private float viewingDistance = 2.3f;
        [SerializeField] private float heightOffset;

        [Header("Flow events")]
        [SerializeField] private UnityEvent onStarted = new UnityEvent();
        [SerializeField] private UnityEvent onCompleted = new UnityEvent();
        [SerializeField] private UnityEvent onCancelled = new UnityEvent();

        public bool IsRunning { get; private set; }
        public bool IsPaused { get; private set; }
        public double EffectiveElapsedSeconds { get; private set; }
        public double PausedSeconds => totalPausedSeconds +
            (IsPaused ? Math.Max(0d, Time.realtimeSinceStartupAsDouble - pauseStartedRealtime) : 0d);
        public CBTStage CurrentStage { get; private set; } = CBTStage.None;
        public CBTSupportLevel PresentedSupport { get; private set; } = CBTSupportLevel.Standard;
        public string AnonymousSessionId { get; private set; }
        public string CurrentLogPath => logger != null ? logger.FilePath : string.Empty;
        public UnityEvent OnStarted => onStarted;
        public UnityEvent OnCompleted => onCompleted;
        public UnityEvent OnCancelled => onCancelled;

        private AudioSource audioSource;
        private CBTPanelView view;
        private Coroutine sessionCoroutine;
        private CBTSessionLogger logger;
        private string requestedSessionId;
        private string selectedThoughtId;
        private string thoughtBranchId;
        private string selectedBalanceId;
        private string selectedBalanceText;
        private List<CBTSessionConfig.Choice> activeBalanceChoices;
        private double stageStartEffectiveSeconds;
        private double thoughtFirstResponseSeconds;
        private double balanceFirstResponseSeconds;
        private double totalPausedSeconds;
        private double pauseStartedRealtime;
        private bool stageOpen;
        private bool completionEventSent;
        private bool cancellationEventSent;
        private bool hasPendingDecision;
        private CBTSupportDecision pendingDecision;

        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.loop = false;
            audioSource.spatialBlend = 0f;
        }

        [ContextMenu("Start CBT Session")]
        public void StartSession()
        {
            if (!Application.isPlaying || !isActiveAndEnabled)
                return;
            if (IsRunning)
            {
                Log("duplicate_start_ignored", responseStatus: "already_running");
                return;
            }
            if (!ValidateBeforeStart())
                return;
            if (view == null && !BuildView())
                return;

            ResetSessionState();
            AnonymousSessionId = string.IsNullOrWhiteSpace(requestedSessionId)
                ? Guid.NewGuid().ToString("N")
                : requestedSessionId;
            try
            {
                logger = new CBTSessionLogger(AnonymousSessionId, config.flowVersion, experimentMode);
            }
            catch (Exception exception)
            {
                logger = null;
                Debug.LogError("CBT logging could not start: " + exception.Message, this);
            }

            IsRunning = true;
            view.Show(playerCamera, viewingDistance, heightOffset);
            view.HideOptions();
            Log("session_started", supportReason: "initial_standard_support");
            Log("pacing_configured", responseStatus: config.useQuickPaging ? "quick_pages" : "fixed_stage_budgets",
                supportReason: config.useQuickPaging
                    ? "page_seconds:" + config.readingPageSeconds.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)
                        + ";advance_on_selection:" + config.advanceOnSelection
                    : "configured_total_seconds:" + config.expectedTotalSeconds);
            onStarted.Invoke();
            sessionCoroutine = StartCoroutine(RunSession());
        }

        public void SetAnonymousSessionId(string anonymousSessionId)
        {
            if (IsRunning)
                throw new InvalidOperationException("The CBT session ID cannot change while a session is running.");
            requestedSessionId = string.IsNullOrWhiteSpace(anonymousSessionId)
                ? string.Empty
                : anonymousSessionId.Trim();
        }

        public void SubmitSupportDecision(CBTSupportDecision decision)
        {
            hasPendingDecision = true;
            pendingDecision = decision;
            Log(
                "support_decision_received",
                responseStatus: decision.isValid ? "marked_valid" : "marked_invalid",
                supportReason: decision.reason,
                decisionUtc: decision.decisionUtcUnixMilliseconds,
                decisionMonotonic: decision.decisionMonotonicSeconds);
        }

        public void PauseSession()
        {
            PauseInternal("user_pause");
        }

        public void ResumeSession()
        {
            if (!IsRunning || !IsPaused) return;
            totalPausedSeconds += Math.Max(0d, Time.realtimeSinceStartupAsDouble - pauseStartedRealtime);
            IsPaused = false;
            audioSource.UnPause();
            if (view != null) view.SetPaused(false);
            Log("session_resumed", responseStatus: "user_resume");
        }

        public void CancelSession()
        {
            CancelInternal("user_cancelled", true);
        }

        private IEnumerator RunSession()
        {
            yield return RunPageStage(
                CBTStage.Transition,
                "阶段 1 · 过渡与说明",
                config.transitionPages,
                config.transitionSeconds,
                string.Empty,
                false);
            if (!IsRunning) yield break;

            yield return RunIdentifyStage();
            if (!IsRunning) yield break;

            ApplySupportAtCheckpoint(CBTStage.FactAndInterpretation);
            yield return RunPageStage(
                CBTStage.FactAndInterpretation,
                "阶段 3 · 区分事实与解释",
                config.factAndInterpretationPages,
                config.factAndInterpretationSeconds,
                "这是虚构教学示例，不代表你的经历。",
                true);
            if (!IsRunning) yield break;

            string evidenceContext = UsesExampleBranch()
                ? "练习示例：所以，我的能力一直都不行。"
                : "正在查看：" + FindChoiceText(config.thoughtChoices, selectedThoughtId);
            yield return RunPageStage(
                CBTStage.ReviewEvidence,
                "阶段 4 · 检查证据",
                config.evidencePages,
                config.evidenceSeconds,
                evidenceContext,
                UsesExampleBranch());
            if (!IsRunning) yield break;

            ApplySupportAtCheckpoint(CBTStage.BalancedThought);
            yield return RunBalanceStage();
            if (!IsRunning) yield break;

            yield return RunActionStage();
            if (!IsRunning) yield break;

            CompleteNormally();
        }

        private IEnumerator RunIdentifyStage()
        {
            BeginStage(CBTStage.IdentifyThought);
            selectedThoughtId = null;
            thoughtFirstResponseSeconds = -1d;
            view.SetReading(
                "阶段 2 · 识别想法",
                config.identifyPrompt,
                string.Empty,
                false,
                PresentedSupport);
            view.ShowOptions(config.thoughtChoices, selectedThoughtId, OnThoughtSelected);
            PlayAudio(config.identifyPromptAudio);

            yield return WaitForChoice(config.identifySeconds, true);
            StopAudio();
            if (!IsRunning) yield break;

            if (string.IsNullOrEmpty(selectedThoughtId))
            {
                thoughtBranchId = "EXAMPLE";
                Log(
                    "thought_choice_final",
                    optionId: "NONE",
                    branchId: thoughtBranchId,
                    responseStatus: "unanswered",
                    reactionTime: -1d);
            }
            else
            {
                thoughtBranchId = selectedThoughtId == "D" ? "EXAMPLE" : selectedThoughtId;
                Log(
                    "thought_choice_final",
                    optionId: selectedThoughtId,
                    branchId: thoughtBranchId,
                    responseStatus: selectedThoughtId == "D" ? "example_requested" : "answered",
                    reactionTime: thoughtFirstResponseSeconds);
            }
            view.HideOptions();
            EndStage("completed");
        }

        private IEnumerator RunBalanceStage()
        {
            BeginStage(CBTStage.BalancedThought);
            selectedBalanceId = null;
            selectedBalanceText = null;
            balanceFirstResponseSeconds = -1d;

            CBTSessionConfig.BalanceBranch branch =
                config.FindBalanceBranch(UsesExampleBranch() ? "EXAMPLE" : thoughtBranchId);
            activeBalanceChoices = new List<CBTSessionConfig.Choice>();
            if (branch != null && branch.choices != null)
                activeBalanceChoices.AddRange(branch.choices);
            activeBalanceChoices.Add(config.noSuitableBalanceChoice);

            string context = UsesExampleBranch()
                ? "练习示例"
                : "正在查看：" + FindChoiceText(config.thoughtChoices, selectedThoughtId);
            view.SetReading(
                "阶段 5 · 形成平衡想法",
                config.balancePrompt,
                context,
                UsesExampleBranch(),
                PresentedSupport);
            view.ShowOptions(activeBalanceChoices, selectedBalanceId, OnBalanceSelected);
            PlayAudio(config.balancePromptAudio);

            yield return WaitForChoice(config.balanceSeconds, false);
            StopAudio();
            if (!IsRunning) yield break;

            if (string.IsNullOrEmpty(selectedBalanceId))
            {
                Log(
                    "balance_choice_final",
                    optionId: "NONE",
                    branchId: thoughtBranchId,
                    responseStatus: "unanswered",
                    reactionTime: -1d);
            }
            else
            {
                Log(
                    "balance_choice_final",
                    optionId: selectedBalanceId,
                    branchId: thoughtBranchId,
                    responseStatus: selectedBalanceId == "NO_FIT" ? "no_suitable_statement" : "answered",
                    reactionTime: balanceFirstResponseSeconds);
            }
            view.HideOptions();
            EndStage("completed");
        }

        private IEnumerator RunActionStage()
        {
            BeginStage(CBTStage.SmallAction);
            view.HideOptions();
            string summary = string.IsNullOrEmpty(selectedBalanceText)
                ? "可以暂时保留不确定，不必现在就得出结论。"
                : "你愿意尝试的表述：\n“" + selectedBalanceText + "”";
            view.SetReading(
                "阶段 6 · 小行动与结束",
                summary,
                string.Empty,
                UsesExampleBranch(),
                PresentedSupport);
            yield return WaitUntilEffective(EffectiveElapsedSeconds +
                (config.useQuickPaging ? config.readingPageSeconds : config.actionSummarySeconds));
            if (!IsRunning) yield break;

            float remaining = config.actionSeconds - config.actionSummarySeconds;
            yield return RunPagesWithinStage(
                "阶段 6 · 小行动与结束",
                config.actionPages,
                remaining,
                string.Empty,
                UsesExampleBranch());
            if (!IsRunning) yield break;
            EndStage("completed");
        }

        private IEnumerator RunPageStage(
            CBTStage stage,
            string phaseTitle,
            CBTSessionConfig.Page[] pages,
            float duration,
            string context,
            bool showExample)
        {
            BeginStage(stage);
            view.HideOptions();
            yield return RunPagesWithinStage(phaseTitle, pages, duration, context, showExample);
            if (!IsRunning) yield break;
            EndStage("completed");
        }

        private IEnumerator RunPagesWithinStage(
            string phaseTitle,
            CBTSessionConfig.Page[] source,
            float duration,
            string context,
            bool showExample)
        {
            List<CBTPresentationPage> pages = config.BuildPages(source, PresentedSupport);
            if (pages.Count == 0)
            {
                yield return WaitUntilEffective(EffectiveElapsedSeconds + duration);
                yield break;
            }

            double pagesStart = EffectiveElapsedSeconds;
            for (int i = 0; i < pages.Count; i++)
            {
                view.SetReading(
                    phaseTitle,
                    pages[i].text,
                    context,
                    showExample,
                    PresentedSupport);
                PlayAudio(pages[i].audio);
                double pageEnd = config.useQuickPaging
                    ? EffectiveElapsedSeconds + ReadingSeconds(pages[i].audio)
                    : pagesStart + duration * (i + 1d) / pages.Count;
                yield return WaitUntilEffective(pageEnd);
                StopAudio();
                if (!IsRunning) yield break;
            }
        }

        private float ReadingSeconds(AudioClip clip)
        {
            if (clip != null && clip.length > config.readingPageSeconds + 0.01f)
                Debug.LogWarning("CBT page audio exceeds the quick reading slot; keeping the sentence intact. Shorten the clip to meet the configured page duration.", this);
            return Mathf.Max(config.readingPageSeconds, clip != null ? clip.length : 0f);
        }

        private IEnumerator WaitForChoice(float timeout, bool thoughtChoice)
        {
            double target = EffectiveElapsedSeconds + timeout;
            while (IsRunning && EffectiveElapsedSeconds < target)
            {
                if (!IsPaused && config.useQuickPaging && config.advanceOnSelection &&
                    !string.IsNullOrEmpty(thoughtChoice ? selectedThoughtId : selectedBalanceId))
                    yield break;
                yield return null;
                if (!IsRunning || IsPaused) continue;
                EffectiveElapsedSeconds = Math.Min(target, EffectiveElapsedSeconds + Time.unscaledDeltaTime);
            }
        }

        private IEnumerator WaitUntilEffective(double target)
        {
            while (IsRunning && EffectiveElapsedSeconds < target)
            {
                yield return null;
                if (!IsRunning || IsPaused) continue;
                EffectiveElapsedSeconds = Math.Min(
                    target,
                    EffectiveElapsedSeconds + Time.unscaledDeltaTime);
            }
        }

        private void OnThoughtSelected(string optionId)
        {
            if (!IsRunning || IsPaused || CurrentStage != CBTStage.IdentifyThought) return;
            if (string.IsNullOrEmpty(FindChoiceText(config.thoughtChoices, optionId))) return;
            if (config.useQuickPaging && config.advanceOnSelection && !string.IsNullOrEmpty(selectedThoughtId)) return;
            selectedThoughtId = optionId;
            double reaction = EffectiveElapsedSeconds - stageStartEffectiveSeconds;
            if (thoughtFirstResponseSeconds < 0d) thoughtFirstResponseSeconds = reaction;
            view.SetSelectedOption(selectedThoughtId, config.thoughtChoices);
            Log(
                "thought_choice_changed",
                optionId: selectedThoughtId,
                branchId: selectedThoughtId == "D" ? "EXAMPLE" : selectedThoughtId,
                responseStatus: "selected",
                reactionTime: reaction);
            if (config.useQuickPaging && config.advanceOnSelection) view.HideOptions();
        }

        private void OnBalanceSelected(string optionId)
        {
            if (!IsRunning || IsPaused || CurrentStage != CBTStage.BalancedThought) return;
            if (string.IsNullOrEmpty(FindChoiceText(activeBalanceChoices, optionId))) return;
            if (config.useQuickPaging && config.advanceOnSelection && !string.IsNullOrEmpty(selectedBalanceId)) return;
            selectedBalanceId = optionId;
            selectedBalanceText = optionId == "NO_FIT"
                ? null
                : FindChoiceText(activeBalanceChoices, optionId);
            double reaction = EffectiveElapsedSeconds - stageStartEffectiveSeconds;
            if (balanceFirstResponseSeconds < 0d) balanceFirstResponseSeconds = reaction;
            view.SetSelectedOption(selectedBalanceId, activeBalanceChoices);
            Log(
                "balance_choice_changed",
                optionId: selectedBalanceId,
                branchId: thoughtBranchId,
                responseStatus: optionId == "NO_FIT" ? "no_suitable_statement" : "selected",
                reactionTime: reaction);
            if (config.useQuickPaging && config.advanceOnSelection) view.HideOptions();
        }

        private void ApplySupportAtCheckpoint(CBTStage checkpoint)
        {
            string reason;
            string invalidReason = "no_valid_decision";
            long decisionUtc = 0;
            double decisionMonotonic = 0d;
            if (experimentMode == CBTExperimentMode.Fixed)
            {
                PresentedSupport = fixedSupportLevel;
                reason = "fixed_mode_configuration";
            }
            else if (hasPendingDecision && DecisionIsUsable(pendingDecision, out invalidReason))
            {
                PresentedSupport = pendingDecision.supportLevel;
                reason = pendingDecision.reason;
                decisionUtc = pendingDecision.decisionUtcUnixMilliseconds;
                decisionMonotonic = pendingDecision.decisionMonotonicSeconds;
            }
            else
            {
                PresentedSupport = CBTSupportLevel.Standard;
                reason = hasPendingDecision
                    ? "adaptive_fallback:" + invalidReason
                    : "adaptive_fallback:no_valid_decision";
                if (hasPendingDecision)
                {
                    decisionUtc = pendingDecision.decisionUtcUnixMilliseconds;
                    decisionMonotonic = pendingDecision.decisionMonotonicSeconds;
                }
            }

            Log(
                "support_applied",
                stageOverride: checkpoint,
                responseStatus: experimentMode.ToString(),
                supportReason: reason,
                decisionUtc: decisionUtc,
                decisionMonotonic: decisionMonotonic);
            hasPendingDecision = false;
        }

        private static bool DecisionIsUsable(CBTSupportDecision decision, out string reason)
        {
            if (!decision.isValid)
            {
                reason = "upstream_marked_invalid";
                return false;
            }
            if (decision.decisionUtcUnixMilliseconds <= 0)
            {
                reason = "missing_decision_utc";
                return false;
            }
            long fiveMinutesAhead = DateTimeOffset.UtcNow.AddMinutes(5).ToUnixTimeMilliseconds();
            if (decision.decisionUtcUnixMilliseconds > fiveMinutesAhead)
            {
                reason = "decision_time_in_future";
                return false;
            }
            if (string.IsNullOrWhiteSpace(decision.reason))
            {
                reason = "missing_reason";
                return false;
            }
            reason = string.Empty;
            return true;
        }

        private void BeginStage(CBTStage stage)
        {
            CurrentStage = stage;
            stageStartEffectiveSeconds = EffectiveElapsedSeconds;
            stageOpen = true;
            Log("stage_started");
        }

        private void EndStage(string status)
        {
            if (!stageOpen) return;
            Log("stage_ended", responseStatus: status);
            stageOpen = false;
        }

        private void CompleteNormally()
        {
            if (!IsRunning || completionEventSent) return;
            StopAudio();
            IsRunning = false;
            IsPaused = false;
            sessionCoroutine = null;
            CurrentStage = CBTStage.Completed;
            if (!config.useQuickPaging) EffectiveElapsedSeconds = config.expectedTotalSeconds;
            Log("session_completed", responseStatus: "normal_completion");
            if (view != null) view.Hide();
            completionEventSent = true;
            hasPendingDecision = false;
            onCompleted.Invoke();
        }

        private void PauseInternal(string reason)
        {
            if (!IsRunning || IsPaused) return;
            IsPaused = true;
            pauseStartedRealtime = Time.realtimeSinceStartupAsDouble;
            audioSource.Pause();
            if (view != null) view.SetPaused(true);
            Log("session_paused", responseStatus: reason);
        }

        private void CancelInternal(string reason, bool invokeEvent)
        {
            if (!IsRunning) return;
            if (IsPaused)
            {
                totalPausedSeconds += Math.Max(0d, Time.realtimeSinceStartupAsDouble - pauseStartedRealtime);
                IsPaused = false;
            }
            if (sessionCoroutine != null)
                StopCoroutine(sessionCoroutine);
            sessionCoroutine = null;
            StopAudio();
            if (stageOpen) EndStage("cancelled");
            IsRunning = false;
            CurrentStage = CBTStage.Cancelled;
            Log("session_cancelled", responseStatus: reason);
            hasPendingDecision = false;
            if (view != null) view.Hide();
            if (invokeEvent && !cancellationEventSent)
            {
                cancellationEventSent = true;
                onCancelled.Invoke();
            }
        }

        private void PlayAudio(AudioClip clip)
        {
            StopAudio();
            if (clip == null) return;
            audioSource.clip = clip;
            audioSource.Play();
        }

        private void StopAudio()
        {
            if (audioSource == null) return;
            audioSource.Stop();
            audioSource.clip = null;
        }

        private bool ValidateBeforeStart()
        {
            if (config == null)
            {
                Debug.LogError("Assign a CBT Session Config before starting CBT.", this);
                return false;
            }
            if (!config.ValidateConfiguration(out string report))
            {
                Debug.LogError("CBT cannot start because its configuration is invalid:\n" + report, this);
                return false;
            }
            if (playerCamera == null && Camera.main != null)
                playerCamera = Camera.main.transform;
            if (playerCamera == null || sourceFont == null)
            {
                Debug.LogError("CBT requires the XR player camera and a Chinese-capable source font.", this);
                return false;
            }
            return true;
        }

        private bool BuildView()
        {
            GameObject viewObject = new GameObject("CBT Cognitive Restructuring UI");
            viewObject.transform.SetParent(transform, false);
            view = viewObject.AddComponent<CBTPanelView>();
            if (view.Build(
                playerCamera,
                sourceFont,
                viewingDistance,
                heightOffset,
                PauseSession,
                ResumeSession,
                CancelSession))
                return true;

            Destroy(viewObject);
            view = null;
            return false;
        }

        private void ResetSessionState()
        {
            StopAudio();
            IsRunning = false;
            IsPaused = false;
            EffectiveElapsedSeconds = 0d;
            totalPausedSeconds = 0d;
            CurrentStage = CBTStage.None;
            PresentedSupport = CBTSupportLevel.Standard;
            selectedThoughtId = null;
            thoughtBranchId = null;
            selectedBalanceId = null;
            selectedBalanceText = null;
            activeBalanceChoices = null;
            thoughtFirstResponseSeconds = -1d;
            balanceFirstResponseSeconds = -1d;
            stageOpen = false;
            completionEventSent = false;
            cancellationEventSent = false;
        }

        private bool UsesExampleBranch()
        {
            return string.Equals(thoughtBranchId, "EXAMPLE", StringComparison.Ordinal);
        }

        private static string FindChoiceText(
            IReadOnlyList<CBTSessionConfig.Choice> choices,
            string id)
        {
            if (choices == null || string.IsNullOrEmpty(id)) return string.Empty;
            for (int i = 0; i < choices.Count; i++)
                if (choices[i] != null && string.Equals(choices[i].id, id, StringComparison.Ordinal))
                    return choices[i].text;
            return string.Empty;
        }

        private void Log(
            string eventType,
            string optionId = "",
            string branchId = "",
            string responseStatus = "",
            string supportReason = "",
            double reactionTime = -1d,
            long decisionUtc = 0,
            double decisionMonotonic = 0d,
            CBTStage? stageOverride = null)
        {
            if (logger == null) return;
            logger.Log(
                eventType,
                stageOverride ?? CurrentStage,
                EffectiveElapsedSeconds,
                PausedSeconds,
                optionId,
                branchId,
                responseStatus,
                PresentedSupport,
                supportReason,
                reactionTime,
                decisionUtc,
                decisionMonotonic);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) PauseInternal("application_pause");
        }

        private void OnApplicationQuit()
        {
            CancelInternal("application_quit", false);
        }

        private void OnDisable()
        {
            CancelInternal("component_disabled", true);
        }

        private void OnValidate()
        {
            viewingDistance = Mathf.Max(1.5f, viewingDistance);
        }
    }
}
