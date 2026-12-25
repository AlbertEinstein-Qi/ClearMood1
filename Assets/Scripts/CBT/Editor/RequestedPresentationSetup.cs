using ClearMood.STAI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ClearMood.CBT.Editor
{
    public static class RequestedPresentationSetup
    {
        [MenuItem("Tools/ClearMood/Apply Requested UI Heights and CBT Paging")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new System.InvalidOperationException("Stop Play Mode first.");
            var hall = Object.FindObjectOfType<HallSTAIFlow>(true);
            var exam = Object.FindObjectOfType<ExamQuestionController>(true);
            var cbt = Object.FindObjectOfType<CBTSessionController>(true);
            if (hall == null || exam == null || cbt == null)
                throw new System.InvalidOperationException("Load both the hall and Space2 scenes first.");
            var serialized = new SerializedObject(cbt);
            var config = serialized.FindProperty("config").objectReferenceValue as CBTSessionConfig;
            if (config == null) throw new System.InvalidOperationException("CBT config is missing.");
            Undo.RecordObjects(new Object[] { hall, exam, config }, "Set requested UI heights and CBT paging");
            hall.panelWorldHeight = 2.5f;
            var position = exam.initialVASPosition;
            position.y = 0.73f;
            exam.initialVASPosition = position;
            config.useQuickPaging = true;
            config.readingPageSeconds = 3f;
            config.advanceOnSelection = true;
            config.flowVersion = "CBT_PAGED_2.0";
            string report;
            if (!config.ValidateConfiguration(out report)) throw new System.InvalidOperationException(report);
            EditorUtility.SetDirty(config);
            EditorUtility.SetDirty(hall);
            EditorUtility.SetDirty(exam);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(hall.gameObject.scene);
            EditorSceneManager.MarkSceneDirty(exam.gameObject.scene);
            if (!EditorSceneManager.SaveScene(hall.gameObject.scene) || !EditorSceneManager.SaveScene(exam.gameObject.scene))
                throw new System.InvalidOperationException("Could not save both scenes.");
        }
    }
}
