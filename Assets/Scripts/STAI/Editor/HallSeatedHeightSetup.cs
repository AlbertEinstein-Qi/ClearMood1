using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ClearMood.STAI.Editor
{
    public static class HallSeatedHeightSetup
    {
        [MenuItem("Tools/ClearMood/STAI/Apply Hall Seated Height")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new System.InvalidOperationException("Stop Play Mode before saving hall height.");

            var flow = Object.FindObjectOfType<HallSTAIFlow>(true);
            if (flow == null || flow.hallSpawn == null || flow.questionnaire == null)
                throw new System.InvalidOperationException("Load the configured hall scene first.");

            Undo.RecordObjects(new Object[] { flow.hallSpawn, flow.questionnaire }, "Set hall seated height");
            var position = flow.hallSpawn.position;
            position.y = 1.6f;
            flow.hallSpawn.position = position;
            flow.questionnaire.verticalOffset = 0.1f;
            EditorUtility.SetDirty(flow.questionnaire);
            EditorSceneManager.MarkSceneDirty(flow.gameObject.scene);
            if (!EditorSceneManager.SaveScene(flow.gameObject.scene))
                throw new System.InvalidOperationException("Could not save the hall scene.");
        }
    }
}
