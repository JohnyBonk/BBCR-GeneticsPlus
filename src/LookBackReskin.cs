using HarmonyLib;

namespace BBCR.GeneticsPlus
{
    /// <summary>
    /// Removes the look-back mechanic. Vanilla GameCamera.LateUpdate is the only place that reads the
    /// "LookBack" action: while it is held (and the camera is controllable) the rig gets a 180 degree yaw
    /// offset (transform.rotation = targetTra.rotation * Quaternion.Euler(0, 180, 0) * Euler(_offsetRot)),
    /// turning the view around. With Gameplay.RemoveLookBack this prefix on InputManager.GetDigitalInput
    /// reports the "LookBack" action as never pressed, so the camera stays in the normal forward view; it
    /// covers every input path (Rewired keyboard/mouse/gamepad and Steam Input, which both go through
    /// GetDigitalInput).
    /// </summary>
    [HarmonyPatch(typeof(InputManager), "GetDigitalInput")]
    internal static class LookBackInputPatch
    {
        private static bool Prefix(string id, ref bool __result)
        {
            if (!GeneticsPlusPlugin.Enabled.Value || !GeneticsPlusPlugin.RemoveLookBack.Value) return true;
            if (id != "LookBack") return true;
            __result = false;
            return false;
        }
    }
}
