#if UNITY_EDITOR
using System.Collections.Generic;
using ClearMood.Mindfulness;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace ClearMood.CBT.Editor
{
    public static class CBTSceneSetup
    {
        private const string ConfigPath = "Assets/Scripts/CBT/CBTSessionConfig.asset";
        private const string FontPath = "Assets/Scripts/Mindfulness/NotoSansCJKsc-Regular.otf";
        private const string ControllerName = "CBT Session Controller";
        private const string VASControllerName = "CBT Anxiety VAS Controller";

        [MenuItem("Tools/ClearMood/Configure CBT in Space2")]
        public static void Configure()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != "Assets/Space2.unity")
            {
                Debug.LogError("Open Assets/Space2.unity before configuring CBT.");
                return;
            }

            CBTSessionConfig config = AssetDatabase.LoadAssetAtPath<CBTSessionConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<CBTSessionConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }

            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            Camera playerCamera = Camera.main;
            MindfulnessSequence mindfulness = Object.FindObjectOfType<MindfulnessSequence>();
            if (sourceFont == null || playerCamera == null || mindfulness == null)
            {
                Debug.LogError("CBT setup requires the Chinese font, Main Camera, and MindfulnessSequence.");
                return;
            }

            GameObject controllerObject = GameObject.Find(ControllerName);
            if (controllerObject == null)
            {
                controllerObject = new GameObject(ControllerName);
                Undo.RegisterCreatedObjectUndo(controllerObject, "Create CBT Session Controller");
            }

            CBTSessionController controller = controllerObject.GetComponent<CBTSessionController>();
            if (controller == null)
                controller = Undo.AddComponent<CBTSessionController>(controllerObject);

            var serializedController = new SerializedObject(controller);
            serializedController.FindProperty("config").objectReferenceValue = config;
            serializedController.FindProperty("playerCamera").objectReferenceValue = playerCamera.transform;
            serializedController.FindProperty("sourceFont").objectReferenceValue = sourceFont;
            serializedController.FindProperty("experimentMode").enumValueIndex =
                (int)CBTExperimentMode.Fixed;
            serializedController.FindProperty("fixedSupportLevel").enumValueIndex =
                (int)CBTSupportLevel.Standard;
            serializedController.FindProperty("viewingDistance").floatValue = 2.3f;
            serializedController.FindProperty("heightOffset").floatValue = 0f;
            serializedController.ApplyModifiedProperties();

            GameObject vasObject = GameObject.Find(VASControllerName);
            if (vasObject == null)
            {
                vasObject = new GameObject(VASControllerName);
                Undo.RegisterCreatedObjectUndo(vasObject, "Create CBT Anxiety VAS Controller");
            }

            CBTAnxietyVASController vasController =
                vasObject.GetComponent<CBTAnxietyVASController>();
            if (vasController == null)
                vasController = Undo.AddComponent<CBTAnxietyVASController>(vasObject);

            var serializedVAS = new SerializedObject(vasController);
            serializedVAS.FindProperty("playerCamera").objectReferenceValue = playerCamera.transform;
            serializedVAS.FindProperty("sourceFont").objectReferenceValue = sourceFont;
            serializedVAS.FindProperty("cbtController").objectReferenceValue = controller;
            serializedVAS.FindProperty("viewingDistance").floatValue = 2.1f;
            serializedVAS.FindProperty("heightOffset").floatValue = 0f;
            serializedVAS.ApplyModifiedProperties();

            ConfigureFlowBindings(mindfulness, controller, vasController);

            EditorUtility.SetDirty(config);
            EditorUtility.SetDirty(controller);
            EditorUtility.SetDirty(vasController);
            EditorUtility.SetDirty(mindfulness);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log(
                "CBT configured: Mindfulness -> pre-CBT VAS -> CBT -> post-CBT VAS.");
        }

        private static void ConfigureFlowBindings(
            MindfulnessSequence mindfulness,
            CBTSessionController controller,
            CBTAnxietyVASController vasController)
        {
            RemovePersistentListeners(
                mindfulness.OnCompleted,
                controller,
                nameof(CBTSessionController.StartSession));
            RemovePersistentListeners(
                mindfulness.OnCompleted,
                vasController,
                nameof(CBTAnxietyVASController.ShowPreCBT));
            UnityEventTools.AddPersistentListener(
                mindfulness.OnCompleted,
                new UnityAction(vasController.ShowPreCBT));

            RemovePersistentListeners(
                vasController.OnPreCompleted,
                controller,
                nameof(CBTSessionController.StartSession));
            UnityEventTools.AddPersistentListener(
                vasController.OnPreCompleted,
                new UnityAction(controller.StartSession));

            RemovePersistentListeners(
                controller.OnCompleted,
                vasController,
                nameof(CBTAnxietyVASController.ShowPostCBT));
            UnityEventTools.AddPersistentListener(
                controller.OnCompleted,
                new UnityAction(vasController.ShowPostCBT));
        }

        [MenuItem("Tools/ClearMood/Validate CBT Setup")]
        public static void ValidateSetup()
        {
            var errors = new List<string>();
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != "Assets/Space2.unity")
                errors.Add("Assets/Space2.unity must be the active scene.");

            CBTSessionController[] controllers = Object.FindObjectsOfType<CBTSessionController>(true);
            if (controllers.Length != 1)
                errors.Add($"Expected exactly one CBTSessionController, found {controllers.Length}.");

            MindfulnessSequence[] mindfulnessSequences = Object.FindObjectsOfType<MindfulnessSequence>(true);
            if (mindfulnessSequences.Length != 1)
                errors.Add($"Expected exactly one MindfulnessSequence, found {mindfulnessSequences.Length}.");

            CBTAnxietyVASController[] vasControllers =
                Object.FindObjectsOfType<CBTAnxietyVASController>(true);
            if (vasControllers.Length != 1)
                errors.Add(
                    $"Expected exactly one CBTAnxietyVASController, found {vasControllers.Length}.");

            CBTSessionConfig config = AssetDatabase.LoadAssetAtPath<CBTSessionConfig>(ConfigPath);
            if (config == null)
            {
                errors.Add($"Missing configuration asset at {ConfigPath}.");
            }
            else if (!config.ValidateConfiguration(out string report))
            {
                errors.Add("Invalid CBT configuration:\n" + report);
            }

            if (controllers.Length == 1)
                ValidateController(controllers[0], config, errors);

            if (vasControllers.Length == 1)
                ValidateVASController(vasControllers[0], controllers, errors);

            if (controllers.Length == 1 && mindfulnessSequences.Length == 1 &&
                vasControllers.Length == 1)
            {
                ValidateFlowBindings(
                    mindfulnessSequences[0],
                    controllers[0],
                    vasControllers[0],
                    errors);
            }

            if (errors.Count > 0)
            {
                Debug.LogError("CBT setup validation failed:\n- " + string.Join("\n- ", errors));
                return;
            }

            Debug.Log(
                $"CBT setup validation passed: {config.flowVersion}, " +
                $"{config.TotalStageSeconds:0.###} effective seconds, Fixed/Standard, " +
                "Mindfulness -> pre-CBT VAS -> CBT -> post-CBT VAS.");
        }

        private static void ValidateController(
            CBTSessionController controller,
            CBTSessionConfig expectedConfig,
            List<string> errors)
        {
            var serializedController = new SerializedObject(controller);
            if (serializedController.FindProperty("config").objectReferenceValue != expectedConfig)
                errors.Add("Controller does not reference the canonical CBTSessionConfig asset.");
            if (serializedController.FindProperty("playerCamera").objectReferenceValue == null)
                errors.Add("Controller Player Camera is not assigned.");
            if (serializedController.FindProperty("sourceFont").objectReferenceValue == null)
                errors.Add("Controller Source Font is not assigned.");
            if (serializedController.FindProperty("experimentMode").enumValueIndex !=
                (int)CBTExperimentMode.Fixed)
                errors.Add("Controller Experiment Mode is not Fixed.");
            if (serializedController.FindProperty("fixedSupportLevel").enumValueIndex !=
                (int)CBTSupportLevel.Standard)
                errors.Add("Controller Fixed Support Level is not Standard.");
        }

        private static void ValidateVASController(
            CBTAnxietyVASController vasController,
            CBTSessionController[] controllers,
            List<string> errors)
        {
            var serializedVAS = new SerializedObject(vasController);
            if (serializedVAS.FindProperty("playerCamera").objectReferenceValue == null)
                errors.Add("CBT VAS Player Camera is not assigned.");
            if (serializedVAS.FindProperty("sourceFont").objectReferenceValue == null)
                errors.Add("CBT VAS Source Font is not assigned.");
            Object assignedController =
                serializedVAS.FindProperty("cbtController").objectReferenceValue;
            if (controllers.Length != 1 || assignedController != controllers[0])
                errors.Add("CBT VAS does not reference the scene CBT controller.");
        }

        private static void ValidateFlowBindings(
            MindfulnessSequence mindfulness,
            CBTSessionController controller,
            CBTAnxietyVASController vasController,
            List<string> errors)
        {
            int directStarts = CountPersistentListeners(
                mindfulness.OnCompleted,
                controller,
                nameof(CBTSessionController.StartSession));
            if (directStarts != 0)
                errors.Add(
                    $"Mindfulness must not start CBT directly; found {directStarts} binding(s).");

            int preShows = CountPersistentListeners(
                mindfulness.OnCompleted,
                vasController,
                nameof(CBTAnxietyVASController.ShowPreCBT));
            if (preShows != 1)
                errors.Add($"Expected one Mindfulness -> pre-CBT VAS binding, found {preShows}.");

            int cbtStarts = CountPersistentListeners(
                vasController.OnPreCompleted,
                controller,
                nameof(CBTSessionController.StartSession));
            if (cbtStarts != 1)
                errors.Add($"Expected one pre-CBT VAS -> CBT binding, found {cbtStarts}.");

            int postShows = CountPersistentListeners(
                controller.OnCompleted,
                vasController,
                nameof(CBTAnxietyVASController.ShowPostCBT));
            if (postShows != 1)
                errors.Add($"Expected one CBT -> post-CBT VAS binding, found {postShows}.");
        }

        private static int CountPersistentListeners(
            UnityEvent source,
            Object target,
            string methodName)
        {
            int count = 0;
            for (int i = 0; i < source.GetPersistentEventCount(); i++)
            {
                if (source.GetPersistentTarget(i) == target &&
                    source.GetPersistentMethodName(i) == methodName)
                    count++;
            }
            return count;
        }

        private static void RemovePersistentListeners(
            UnityEvent source,
            Object target,
            string methodName)
        {
            for (int i = source.GetPersistentEventCount() - 1; i >= 0; i--)
                if (source.GetPersistentTarget(i) == target &&
                    source.GetPersistentMethodName(i) == methodName)
                    UnityEventTools.RemovePersistentListener(source, i);
        }
    }
}
#endif
