#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using ClearMood.CBT;
using UnityEngine;
using UnityEngine.UI;

namespace ClearMood.STAI.Editor
{
    public static class PostCBTSTAIValidation
    {
        private static void Require(bool value, string reason)
        { if (!value) throw new InvalidOperationException("Post-CBT STAI check failed: " + reason); }

        public static string RunPlayChecks()
        {
            Require(Application.isPlaying, "enter Play Mode first");
            var actual = UnityEngine.Object.FindObjectOfType<PostCBTSTAIFlow>();
            Require(actual != null, "configure the scene first");
            var root = new GameObject("TEST ONLY Post CBT STAI");
            root.SetActive(false);
            var vas = root.AddComponent<CBTAnxietyVASController>();
            var questionnaire = root.AddComponent<STAIQuestionnaireController>();
            var flow = root.AddComponent<PostCBTSTAIFlow>();
            string directory = Path.Combine(Application.temporaryCachePath, "STAI_SOFTWARE_TESTS", Guid.NewGuid().ToString("N"));
            questionnaire.ValidationRecordDirectory = directory;
            questionnaire.questionBank = actual.questionnaire.questionBank;
            questionnaire.playerCamera = actual.questionnaire.playerCamera;
            questionnaire.chineseSourceFont = actual.questionnaire.chineseSourceFont;
            flow.vasController = vas;
            flow.questionnaire = questionnaire;
            int completed = 0, cancelled = 0;
            flow.OnCompleted.AddListener(() => completed++);
            flow.OnCancelled.AddListener(() => cancelled++);
            try
            {
                root.SetActive(true);
                vas.OnCancelled.Invoke();
                vas.OnPreCompleted.Invoke();
                flow.BeginAfterVAS3();
                Require(!questionnaire.IsRunning && string.IsNullOrEmpty(questionnaire.ResultPath),
                    "cancelled/unconfirmed VAS and VAS2 must not start questionnaire");
                // Simulate a confirmed VAS3 in an isolated fixture; never generate research VAS/Polar data.
                SetBacking(vas, "PostCBTAnxietyVAS", 63f);
                SetBacking(vas, "AnonymousSessionId", "TEST_ONLY_CBT_SESSION");
                vas.OnPostCompleted.Invoke();
                Require(questionnaire.IsRunning, "VAS3 event starts questionnaire");
                string first = questionnaire.ResultPath;
                vas.OnPostCompleted.Invoke();
                Require(questionnaire.ResultPath == first, "repeated VAS3 event creates no parallel attempt");
                questionnaire.NextItem();
                var view = root.GetComponentInChildren<STAIQuestionnaireView>(true);
                view.transform.Find("Response 1").GetComponent<Button>().onClick.Invoke();
                questionnaire.Pause();
                questionnaire.NextItem();
                Require(questionnaire.CurrentItemIndex == 0, "pause blocks navigation");
                questionnaire.Resume();
                questionnaire.Cancel();
                var partial = Read(first);
                Require(partial.phase == "POST_VAS3" && partial.missingCount == 19 &&
                    !partial.hasValidScores && partial.stateScore == -1 && cancelled == 1 && completed == 0,
                    "cancel preserves missing data without normal completion");
                flow.BeginAfterVAS3();
                Require(questionnaire.ResultPath != first, "restart retains earlier attempt");
                questionnaire.NextItem();
                for (int i = 0; i < 20; i++)
                {
                    view.transform.Find("Response 1").GetComponent<Button>().onClick.Invoke();
                    view.transform.Find("Next").GetComponent<Button>().onClick.Invoke();
                }
                var final = Read(questionnaire.ResultPath);
                Require(completed == 1 && questionnaire.IsCompleted && final.hasValidScores && final.stateScore == 50,
                    "20 Chinese answers produce source-key total and one completion");
                Require(final.phase == "POST_VAS3" && final.precedingVASPhase == "T3" && final.precedingVAS == 63f &&
                    final.precedingVAS1 == -1f && final.relatedCBTSessionId == "TEST_ONLY_CBT_SESSION" &&
                    final.sessionId == "TEST_ONLY_CBT_SESSION", "phase, VAS and anonymous session metadata");
                foreach (var answer in final.answers)
                    Require(answer.rawResponse == 1 && answer.responseLabel == "没有或很少时间" && answer.scoredValue > 0,
                        "per-item raw value, Chinese response and scored value are saved");
                string csv = File.ReadAllText(Path.ChangeExtension(questionnaire.ResultPath, ".csv"));
                Require(csv.Contains("POST_VAS3") && csv.Contains("preceding_vas_phase") && csv.Contains("没有或很少时间"),
                    "CSV exports phase and Chinese responses");
                string events = File.ReadAllText(Path.ChangeExtension(questionnaire.ResultPath, ".jsonl"));
                Require(events.Contains("POST_VAS3"), "event log phase");
                vas.OnPostCompleted.Invoke();
                root.SetActive(false);
                root.SetActive(true);
                Require(completed == 1 && !questionnaire.IsRunning && !view.gameObject.activeSelf,
                    "repeat event and re-enable do not reopen completed questionnaire");
                var overrideStore = new STAIRecordStore(final, directory);
                Require(Path.GetFullPath(Path.GetDirectoryName(overrideStore.ResultPath)) == Path.GetFullPath(directory),
                    "test output stays isolated (normalize Windows separators)");
                return "PASS: VAS3 event only, repeat start, pause/resume, partial cancel/restart, 20 Chinese button " +
                    "responses, total 50, POST_VAS3/T3 metadata, JSON/CSV/JSONL and one completion. TEST ONLY: " + directory;
            }
            finally { UnityEngine.Object.Destroy(root); }
        }

        private static STAIResult Read(string path) { return JsonUtility.FromJson<STAIResult>(File.ReadAllText(path)); }
        private static void SetBacking(object instance, string property, object value)
        {
            instance.GetType().GetField("<" + property + ">k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(instance, value);
        }
    }
}
#endif
