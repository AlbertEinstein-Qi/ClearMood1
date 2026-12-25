#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace ClearMood.STAI.Editor
{
    public static class STAIValidation
    {
        private static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException("STAI validation failed: " + message); }

        public static string RunDataChecks()
        {
            Require(STAIBankData.ScoreItem(1, true) == 4 && STAIBankData.ScoreItem(4, true) == 1,
                "reverse scoring");
            Require(STAIBankData.ScoreItem(1, false) == 1 && STAIBankData.ScoreItem(4, false) == 4,
                "forward scoring");
            var bank = SyntheticBank();
            try
            {
                string error;
                Require(bank.data.Validate(STAIForm.State20, out error), "synthetic configuration");
                bank.data.contentAndScoringVerified = false;
                Require(!bank.data.Validate(STAIForm.State20, out error), "unverified instrument must block");
                var record = new STAIResult { form = STAIForm.State20.ToString(), answers = new STAIAnswer[20] };
                for (int i = 0; i < 20; i++) record.answers[i] = new STAIAnswer
                { scale = STAIScale.State.ToString(), rawResponse = 1 };
                Require(record.CalculateScores() && record.stateScore == 20, "minimum total");
                foreach (var answer in record.answers) answer.rawResponse = 4;
                Require(record.CalculateScores() && record.stateScore == 80, "maximum total");
                record.answers[0].rawResponse = 0;
                Require(!record.CalculateScores() && record.stateScore == -1 && record.missingCount == 1,
                    "missing response must not receive total");
                return "PASS: forward/reverse scoring, 20/80 boundaries, missing response, unverified bank guard.";
            }
            finally { UnityEngine.Object.DestroyImmediate(bank); }
        }

        public static string RunPlayChecks()
        {
            return RunPlayChecks(SyntheticBank(), 50);
        }

        public static string RunConfiguredQuestionnaireChecks()
        {
            var bank = UnityEditor.AssetDatabase.LoadAssetAtPath<STAIQuestionBank>(STAISetup.BankPath);
            string error;
            Require(bank != null && bank.data.Validate(STAIForm.State20, out error), "configured bank validation");
            Require(bank.data.version == "STAI-S_COLLEGE_4LEVEL_ZH_2026-10-11_v1", "source version");
            var expectedTexts = new[]
            {
                "我感到紧张、焦虑或烦躁。", "我感到安全。", "我感到紧张不安。", "我感到放松。",
                "我感到心烦意乱，难以平静。", "我感到镇定。", "我容易紧张或着急。", "我感到无忧无虑。",
                "我感到心神不宁。", "我感到沉着。", "我感到慌乱。", "我感到愉快。", "我感到焦虑。",
                "我感到舒适。", "我感到害怕。", "我感到安心。", "我紧张得透不过气。", "我感到满足。",
                "我感到担忧。", "我感到惬意。"
            };
            var expectedOptions = new[] { "没有或很少时间", "小部分时间", "相当多时间", "绝大部分或全部时间" };
            var reverse = new HashSet<int> { 2, 4, 6, 8, 10, 12, 14, 16, 18, 20 };
            Require(bank.data.stateOptions.Length == expectedOptions.Length, "four-level option count");
            for (int i = 0; i < expectedOptions.Length; i++)
                Require(bank.data.stateOptions[i] == expectedOptions[i], "four-level option " + (i + 1));
            var record = new STAIResult { form = STAIForm.State20.ToString(), answers = new STAIAnswer[20] };
            for (int i = 0; i < 20; i++)
            {
                var item = bank.data.items[i];
                Require(item.id == "S" + (i + 1).ToString("00") && item.scale == STAIScale.State,
                    "source order at item " + (i + 1));
                Require(item.reverseScored == reverse.Contains(i + 1), "DOCX scoring key at item " + (i + 1));
                Require(item.text == expectedTexts[i], "DOCX wording at item " + (i + 1));
                record.answers[i] = new STAIAnswer { scale = STAIScale.State.ToString(),
                    reverseScored = item.reverseScored, rawResponse = 1 };
            }
            Require(record.CalculateScores() && record.stateScore == 50, "all response 1 = 50");
            foreach (var answer in record.answers) answer.rawResponse = 4;
            Require(record.CalculateScores() && record.stateScore == 50, "all response 4 = 50");
            foreach (var answer in record.answers) answer.rawResponse = answer.reverseScored ? 4 : 1;
            Require(record.CalculateScores() && record.stateScore == 20, "configured key minimum = 20");
            foreach (var answer in record.answers) answer.rawResponse = answer.reverseScored ? 1 : 4;
            Require(record.CalculateScores() && record.stateScore == 80, "configured key maximum = 80");
            record.answers[0].rawResponse = 0;
            Require(!record.CalculateScores() && record.stateScore == -1, "configured key missing response");
            return "PASS: exact DOCX wording, four response labels, even-item reverse key, totals 50/50, range 20/80, missing response.";
        }

        public static string RunTranslatedPlayChecks()
        {
            Require(Application.isPlaying, "enter Play Mode first");
            RunConfiguredQuestionnaireChecks();
            var bank = UnityEditor.AssetDatabase.LoadAssetAtPath<STAIQuestionBank>(STAISetup.BankPath);
            return RunPlayChecks(UnityEngine.Object.Instantiate(bank), 50);
        }

        private static string RunPlayChecks(STAIQuestionBank bank, int expectedScore)
        {
            Require(Application.isPlaying, "enter Play Mode first");
            var actual = UnityEngine.Object.FindObjectOfType<STAIQuestionnaireController>();
            Require(actual != null && actual.playerCamera != null && actual.chineseSourceFont != null, "scene references");
            var root = new GameObject("TEST ONLY STAI validation");
            var controller = root.AddComponent<STAIQuestionnaireController>();
            string directory = Path.Combine(Application.temporaryCachePath, "STAI_SOFTWARE_TESTS", Guid.NewGuid().ToString("N"));
            controller.ValidationRecordDirectory = directory;
            controller.playerCamera = actual.playerCamera;
            controller.chineseSourceFont = actual.chineseSourceFont;
            controller.questionBank = bank;
            int completed = 0, cancelled = 0;
            controller.OnCompleted.AddListener(() => completed++);
            controller.OnCancelled.AddListener(() => cancelled++);
            try
            {
                controller.BeginAfterVAS1("TEST_ONLY", 50);
                string firstPath = controller.ResultPath;
                controller.BeginAfterVAS1("TEST_ONLY", 50);
                Require(firstPath == controller.ResultPath, "repeated start must not create another attempt");
                var view = root.GetComponentInChildren<STAIQuestionnaireView>(true);
                view.transform.Find("Next").GetComponent<Button>().onClick.Invoke();
                Require(controller.CurrentItemIndex == 0, "start button callback");
                var responseButton = view.transform.Find("Response 1").GetComponent<Button>();
                Require(responseButton.interactable, "first option must be enabled");
                responseButton.onClick.Invoke();
                controller.Pause();
                Require(!responseButton.interactable, "pause disables interaction");
                controller.NextItem();
                Require(controller.CurrentItemIndex == 0, "pause blocks navigation");
                controller.Resume();
                controller.Cancel();
                var partial = JsonUtility.FromJson<STAIResult>(File.ReadAllText(firstPath));
                Require(partial.status == "cancelled" && partial.answers[0].rawResponse == 1 &&
                    partial.missingCount == 19 && partial.stateScore == -1 && completed == 0 && cancelled == 1,
                    "cancel retains partial responses without completing");

                controller.BeginAfterVAS1("TEST_ONLY", 50);
                Require(firstPath != controller.ResultPath, "restart gets a new attempt file");
                controller.NextItem();
                controller.SelectResponse(1);
                controller.SelectResponse(2);
                controller.SelectResponse(1);
                for (int i = 0; i < 20; i++)
                {
                    Require(controller.CurrentItemIndex == i, "item order");
                    if (i > 0) controller.SelectResponse(1);
                    controller.NextItem();
                }
                Require(completed == 1 && controller.IsCompleted && controller.StateScore == expectedScore, "completion score and event");
                var final = JsonUtility.FromJson<STAIResult>(File.ReadAllText(controller.ResultPath));
                Require(final.hasValidScores && final.answers.Length == 20 && final.answers[0].changeCount == 2,
                    "saved final responses and changes");
                Require(final.instrumentVersion == bank.data.version && final.sourceReference == bank.data.sourceReference,
                    "saved source version and translation provenance");
                for (int i = 0; i < 20; i++) Require(final.answers[i].rawResponse == 1 &&
                    final.answers[i].responseLabel == bank.data.stateOptions[0] &&
                    final.answers[i].reverseScored == bank.data.items[i].reverseScored &&
                    final.answers[i].scoredValue == STAIBankData.ScoreItem(1, bank.data.items[i].reverseScored),
                    "saved per-item response and score " + (i + 1));
                controller.NextItem();
                controller.BeginAfterVAS1("TEST_ONLY", 50);
                Require(completed == 1 && !view.gameObject.activeSelf, "repeat submit/start must not reopen or complete twice");
                Require(File.Exists(Path.ChangeExtension(controller.ResultPath, ".csv")) &&
                    File.Exists(Path.ChangeExtension(controller.ResultPath, ".jsonl")), "CSV and event export");
                return "PASS: button callback, pause/resume, repeat start, cancellation/missing data, " +
                    "restart, 20 responses, final score, single completion, JSON/CSV/JSONL. TEST ONLY records: " + directory;
            }
            finally
            {
                controller.Cancel();
                UnityEngine.Object.Destroy(root);
                UnityEngine.Object.Destroy(bank);
            }
        }

        public static string CreateRayProbe()
        {
            Require(Application.isPlaying, "enter Play Mode first");
            Require(GameObject.Find("TEST ONLY STAI Ray Probe") == null, "probe already exists");
            var actual = UnityEngine.Object.FindObjectOfType<STAIQuestionnaireController>();
            var root = new GameObject("TEST ONLY STAI Ray Probe", typeof(RectTransform));
            var view = root.AddComponent<STAIQuestionnaireView>();
            view.Build(actual.playerCamera.GetComponent<Camera>(), actual.chineseSourceFont,
                value => probeSelection = value, () => {}, () => {}, () => {}, () => {}, () => {});
            view.Place(actual.playerCamera, 2f);
            view.ShowItem("软件验证界面", 0, 20,
                new STAIItem { id = "TEST_ONLY", text = "软件验证条目，不是正式量表。" },
                new[] { "测试一", "测试二", "测试三", "测试四" }, 0, 0);
            probeSelection = 0;
            return "Ray probe ready. ValidateRayProbe must be called after a rendered frame.";
        }

        private static int probeSelection;

        public static string ValidateRayProbe()
        {
            var root = GameObject.Find("TEST ONLY STAI Ray Probe");
            Require(root != null, "create probe first");
            var camera = UnityEngine.Object.FindObjectOfType<STAIQuestionnaireController>().playerCamera;
            var button = root.transform.Find("Response 1").GetComponent<Button>();
            var image = button.GetComponent<Image>();
            var hits = new List<RaycastResult>();
            Vector3 from = camera.position, target = button.transform.position;
            var rayData = new TrackedDeviceEventData(EventSystem.current)
            {
                layerMask = ~0,
                rayPoints = new List<Vector3> { from, target + (target - from).normalized * 0.5f }
            };
            root.GetComponent<TrackedDeviceGraphicRaycaster>().Raycast(rayData, hits);
            Require(hits.Exists(hit => hit.gameObject == button.gameObject),
                "front-side ray hit; graphic depth=" + image.depth + "; hit count=" + hits.Count);
            ExecuteEvents.Execute(button.gameObject, rayData, ExecuteEvents.pointerClickHandler);
            Require(probeSelection == 1, "ray target dispatches pointer click callback");
            return "PASS: rendered Canvas XR ray hits response 1 and pointer click reaches callback.";
        }

        public static void RemoveRayProbe()
        {
            var root = GameObject.Find("TEST ONLY STAI Ray Probe");
            if (root != null) UnityEngine.Object.Destroy(root);
        }

        private static STAIQuestionBank SyntheticBank()
        {
            var bank = ScriptableObject.CreateInstance<STAIQuestionBank>();
            bank.data = new STAIBankData
            {
                version = "TEST_ONLY_NOT_STAI", sourceReference = "Software validation; not an instrument",
                contentAndScoringVerified = true, stateInstructions = "软件验证内容，不是正式量表。",
                stateOptions = new[] { "测试一", "测试二", "测试三", "测试四" }, items = new STAIItem[20]
            };
            for (int i = 0; i < 20; i++) bank.data.items[i] = new STAIItem
            {
                id = "TEST_" + (i + 1), scale = STAIScale.State,
                text = "软件验证条目，不是正式量表。", reverseScored = i % 2 == 0
            };
            return bank;
        }
    }
}
#endif
