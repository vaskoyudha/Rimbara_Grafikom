using UnityEngine;
#if UNITY_EDITOR || RIMBARA_SMOKE
using System.Reflection;
#endif

namespace Rimbara.Player
{
    /// <summary>
    /// The vendor ThirdPersonController keeps its orbit yaw/pitch private and
    /// exposes no setter. This adapter is the only place that touches that
    /// state, and only in authoring and opt-in smoke builds, so release
    /// players contain no reflection.
    /// </summary>
    public static class StarterCameraOrbit
    {
        public static void Set(object controller, Transform target, float yaw, float pitch)
        {
            if (target != null) target.rotation = Quaternion.Euler(pitch, yaw, 0f);
#if UNITY_EDITOR || RIMBARA_SMOKE
            if (controller == null) return;
            System.Type type = controller.GetType();
            type.GetField("_cinemachineTargetYaw", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(controller, yaw);
            type.GetField("_cinemachineTargetPitch", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(controller, pitch);
#endif
        }
    }
}
