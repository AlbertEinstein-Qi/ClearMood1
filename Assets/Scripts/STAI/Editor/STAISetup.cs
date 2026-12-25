#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ClearMood.STAI.Editor
{
    public static class STAISetup
    {
        public const string BankPath = "Assets/Scripts/STAI/STAIStateQuestionBank.asset";

        [MenuItem("Tools/ClearMood/STAI/Configure After VAS1")]
        public static void ConfigureMenu() { Debug.Log(Configure()); }

        public static string Configure()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Configure outside Play Mode.");
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.path != "Assets/Space2.unity") throw new InvalidOperationException("Open Space2 first.");
            var exams = UnityEngine.Object.FindObjectsOfType<ExamQuestionController>(true);
            if (exams.Length != 1) throw new InvalidOperationException("Expected one exam controller.");
            STAIQuestionBank bank = AssetDatabase.LoadAssetAtPath<STAIQuestionBank>(BankPath);
            if (bank == null)
            {
                bank = ScriptableObject.CreateInstance<STAIQuestionBank>();
                bank.data.items = new STAIItem[20];
                for (int i = 0; i < 20; i++)
                    bank.data.items[i] = new STAIItem { id = "S" + (i + 1).ToString("D2"), scale = STAIScale.State };
                AssetDatabase.CreateAsset(bank, BankPath);
            }
            STAIQuestionnaireController controller = exams[0].postVAS1STAI;
            if (controller == null)
            {
                var go = GameObject.Find("Post-VAS1 STAI-S Controller");
                if (go == null)
                {
                    go = new GameObject("Post-VAS1 STAI-S Controller");
                    Undo.RegisterCreatedObjectUndo(go, "Create STAI-S controller");
                }
                controller = go.GetComponent<STAIQuestionnaireController>();
                if (controller == null) controller = Undo.AddComponent<STAIQuestionnaireController>(go);
            }
            var exam = exams[0];
            Undo.RecordObject(controller, "Configure STAI-S");
            Undo.RecordObject(exam, "Connect VAS1 to STAI-S");
            controller.questionBank = bank;
            controller.form = STAIForm.State20;
            controller.playerCamera = exam.playerCamera != null ? exam.playerCamera : Camera.main.transform;
            controller.chineseSourceFont = exam.chineseSourceFont != null ? exam.chineseSourceFont :
                AssetDatabase.LoadAssetAtPath<Font>("Assets/Scripts/Mindfulness/NotoSansCJKsc-Regular.otf");
            controller.viewingDistance = 2f;
            if (controller.playerCamera == null || controller.chineseSourceFont == null)
                throw new InvalidOperationException("Missing XR camera or Chinese font.");
            exam.postVAS1STAI = controller;
            EditorUtility.SetDirty(controller);
            EditorUtility.SetDirty(exam);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            string validation;
            bool ready = bank.data.Validate(STAIForm.State20, out validation);
            return "VAS1 -> STAI-S (20) -> healing teleport configured. Bank configuration ready: " + ready +
                ". " + validation;
        }

        [MenuItem("Tools/ClearMood/STAI/Import Authorized Question Bank JSON")]
        public static void ImportMenu()
        {
            string file = EditorUtility.OpenFilePanel("Import original STAI-S wording and key", "", "json");
            if (!string.IsNullOrEmpty(file)) Debug.Log(Import(file));
        }

        public static string Import(string path)
        {
            STAIBankData data = JsonUtility.FromJson<STAIBankData>(File.ReadAllText(path));
            string error;
            if (data == null || !data.Validate(STAIForm.State20, out error))
                throw new InvalidOperationException("Invalid STAI bank; verify original content and scoring key.");
            STAIQuestionBank bank = AssetDatabase.LoadAssetAtPath<STAIQuestionBank>(BankPath);
            if (bank == null) throw new InvalidOperationException("Configure STAI before importing.");
            Undo.RecordObject(bank, "Import verified STAI-S bank");
            bank.data = data;
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
            return "Imported verified question bank: " + data.version;
        }

        [MenuItem("Tools/ClearMood/STAI/Validate Scene Setup")]
        public static void ValidateMenu() { Debug.Log(Validate()); }

        public static string Validate()
        {
            var exams = UnityEngine.Object.FindObjectsOfType<ExamQuestionController>(true);
            if (exams.Length != 1 || exams[0].postVAS1STAI == null)
                throw new InvalidOperationException("STAI scene references are not unique or connected.");
            var controller = exams[0].postVAS1STAI;
            if (controller.form != STAIForm.State20 || controller.playerCamera == null ||
                controller.chineseSourceFont == null || controller.questionBank == null)
                throw new InvalidOperationException("Missing STAI-S scene references.");
            string error;
            bool ready = controller.questionBank.data.Validate(STAIForm.State20, out error);
            return "Scene wiring valid. Bank configuration ready (not psychometric validation): " + ready + ". " + error;
        }
    }
}
#endif
