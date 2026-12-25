using Unity.XR.CoreUtils;
using UnityEngine;

namespace ClearMood.STAI
{
    public static class XRFloorRigSetup
    {
        public static bool Apply(XROrigin rig)
        {
            if (rig == null || rig.Camera == null) return false;
            Transform offset = rig.Camera.transform.parent;
            if (offset == null || offset == rig.transform || !offset.IsChildOf(rig.transform)) return false;
            // Floor tracking supplies physical head height without an additional floor lift.
            rig.CameraFloorOffsetObject = offset.gameObject;
            offset.localPosition = Vector3.zero;
            offset.localRotation = Quaternion.identity;
            offset.localScale = Vector3.one;
            rig.Camera.transform.localScale = Vector3.one;
            rig.CameraYOffset = 0f;
            rig.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
            return true;
        }
    }
}
