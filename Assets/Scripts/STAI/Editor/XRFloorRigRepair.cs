#if UNITY_EDITOR
using System;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ClearMood.STAI.Editor
{
    public static class XRFloorRigRepair
    {
        [MenuItem("Tools/ClearMood/XR/Repair Floor Rig")]
        public static void RepairMenu() { Debug.Log(Repair()); }
        public static string Repair()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            var rigs = UnityEngine.Object.FindObjectsOfType<XROrigin>(true);
            if (rigs.Length != 1 || rigs[0].Camera == null)
                throw new InvalidOperationException("Load Space2 with exactly one XR Origin.");
            var rig = rigs[0];
            var camera = rig.Camera.transform;
            if (camera.parent == null || camera.parent == rig.transform)
                throw new InvalidOperationException("Camera needs a separate Camera Offset parent.");
            Undo.RecordObjects(new UnityEngine.Object[] { rig, camera, camera.parent }, "Repair floor tracking");
            if (!XRFloorRigSetup.Apply(rig)) throw new InvalidOperationException("Invalid rig hierarchy.");
            // Reset the saved preview pose, never a live tracked head pose.
            camera.localPosition = Vector3.zero;
            camera.localRotation = Quaternion.identity;
            EditorUtility.SetDirty(rig);
            EditorUtility.SetDirty(camera);
            EditorUtility.SetDirty(camera.parent);
            var scene = rig.gameObject.scene;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return "Saved floor rig with a valid offset GameObject, zero offset and unit camera scale. No head-height clamp.";
        }
    }
}
#endif
