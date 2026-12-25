#if UNITY_EDITOR
using System;
using ClearMood.CBT;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ClearMood.STAI.Editor
{
    public static class PostCBTSTAISetup
    {
        [MenuItem("Tools/ClearMood/STAI/Configure After VAS3")]
        public static void ConfigureMenu() { Debug.Log(Configure()); }

        public static string Configure()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Configure outside Play Mode.");
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.path != "Assets/Space2.unity") throw new InvalidOperationException("Open Space2 first.");
            var exams = UnityEngine.Object.FindObjectsOfType<ExamQuestionController>(true);
            var vas = UnityEngine.Object.FindObjectsOfType<CBTAnxietyVASController>(true);
            var flows = UnityEngine.Object.FindObjectsOfType<PostCBTSTAIFlow>(true);
            if (exams.Length != 1 || vas.Length != 1 || flows.Length > 1)
                throw new InvalidOperationException("Expected one exam, one CBT VAS and at most one post-CBT flow.");
            var bank = AssetDatabase.LoadAssetAtPath<STAIQuestionBank>(STAISetup.BankPath);
            string error;
            if (bank == null || !bank.data.Validate(STAIForm.State20, out error))
                throw new InvalidOperationException("Import the Chinese STAI-S bank first.");
            PostCBTSTAIFlow flow;
            if (flows.Length == 1) flow = flows[0];
            else
            {
                var root = new GameObject("Post-VAS3 STAI-S Controller");
                Undo.RegisterCreatedObjectUndo(root, "Create post-CBT STAI-S");
                flow = Undo.AddComponent<PostCBTSTAIFlow>(root);
            }
            var questionnaire = flow.questionnaire;
            if (questionnaire == null) questionnaire = flow.GetComponent<STAIQuestionnaireController>();
            if (questionnaire == null) questionnaire = Undo.AddComponent<STAIQuestionnaireController>(flow.gameObject);
            if (questionnaire == exams[0].postVAS1STAI)
                throw new InvalidOperationException("VAS1 and VAS3 require separate questionnaire instances.");
            Undo.RecordObject(flow, "Connect VAS3 STAI flow");
            Undo.RecordObject(questionnaire, "Configure post-CBT Chinese questionnaire");
            flow.vasController = vas[0];
            flow.experiment = exams[0];
            flow.questionnaire = questionnaire;
            questionnaire.questionBank = bank;
            questionnaire.form = STAIForm.State20;
            questionnaire.playerCamera = exams[0].playerCamera;
            questionnaire.chineseSourceFont = exams[0].chineseSourceFont;
            questionnaire.viewingDistance = 2f;
            questionnaire.verticalOffset = 0.2f;
            EditorUtility.SetDirty(flow);
            EditorUtility.SetDirty(questionnaire);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return Validate();
        }

        [MenuItem("Tools/ClearMood/STAI/Validate After VAS3")]
        public static void ValidateMenu() { Debug.Log(Validate()); }

        public static string Validate()
        {
            var flows = UnityEngine.Object.FindObjectsOfType<PostCBTSTAIFlow>(true);
            if (flows.Length != 1) throw new InvalidOperationException("Expected exactly one post-CBT STAI flow.");
            var flow = flows[0];
            if (flow.vasController == null || flow.experiment == null || flow.questionnaire == null)
                throw new InvalidOperationException("Missing post-CBT STAI references.");
            var q = flow.questionnaire;
            if (q == flow.experiment.postVAS1STAI || q.form != STAIForm.State20 ||
                q.playerCamera == null || q.chineseSourceFont == null || q.questionBank == null)
                throw new InvalidOperationException("Invalid independent Chinese STAI-S controller.");
            // Starting is runtime-bound only; Inspector bindings to this method would duplicate it.
            for (int i = 0; i < flow.vasController.OnPostCompleted.GetPersistentEventCount(); i++)
                if (flow.vasController.OnPostCompleted.GetPersistentTarget(i) == flow &&
                    flow.vasController.OnPostCompleted.GetPersistentMethodName(i) == nameof(PostCBTSTAIFlow.BeginAfterVAS3))
                    throw new InvalidOperationException("Remove duplicate Inspector VAS3 -> STAI binding.");
            string error;
            if (!q.questionBank.data.Validate(STAIForm.State20, out error))
                throw new InvalidOperationException(error);
            return "PASS: VAS3 -> independent Chinese STAI-S (20), runtime-only binding; output " + STAIRecordStore.DefaultDirectory;
        }
    }
}
#endif
