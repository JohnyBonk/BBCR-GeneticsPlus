using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace BBCR.GeneticsPlus
{
    /// <summary>
    /// Playtime's jump rope minigame.
    /// Vanilla fills the instructions with
    /// String.Format(LocalizationManager.GetLocalizedText("Hud_Playtime_Instructions"), InputManager.GetInputButtonName("Interact"))
    /// where the localized value is "Time to jump rope!\nPress {0} to jump!". GetInputButtonName("Interact")
    /// returns the gamepad map's button name ("A"), so the text read "Press A to jump!" even though jumping is
    /// actually bound to the Interact action (left mouse button / gamepad A). With Minigames.JumpRopeSpaceJump
    /// the localization value is replaced with "Time to jump rope!\nPress Space to jump!" (no {0} placeholder, so
    /// String.Format leaves it as is) and the jump input becomes the Space bar: Jumprope.Update starts a jump
    /// when InputManager.GetDigitalInput("Interact", true) is true; JumpRopeSpaceJumpPatch's transpiler swaps
    /// that call for JumpRopeInput.GetJumpInput, which returns Rewired's Keyboard.GetKeyDown(KeyCode.Space)
    /// instead of the Interact action.
    /// </summary>
    internal static class JumpRopeInput
    {
        public const string InstructionsKey = "Hud_Playtime_Instructions";
        public const string InstructionsText = "Time to jump rope!\nPress Space to jump!";

        // Replacement for InputManager.GetDigitalInput(string, bool) inside Jumprope.Update only.
        public static bool GetJumpInput(InputManager inputs, string id, bool onDown)
        {
            if (!GeneticsPlusPlugin.Enabled.Value || !GeneticsPlusPlugin.JumpRopeSpaceJump.Value)
                return inputs != null && inputs.GetDigitalInput(id, onDown);
            if (id == "Interact" && onDown)
            {
                bool pressed = SpacePressed();
#if DEBUG_VIEW
                if (pressed) GeneticsPlusPlugin.Log.LogInfo("[JumpRope] Space bar jump input");
#endif
                return pressed;
            }
            return inputs != null && inputs.GetDigitalInput(id, onDown);
        }

        private static bool SpacePressed()
        {
            try
            {
                if (!Rewired.ReInput.isReady) return false;
                var controllers = Rewired.ReInput.controllers;
                var keyboard = controllers != null ? controllers.Keyboard : null;
                return keyboard != null && keyboard.GetKeyDown(UnityEngine.KeyCode.Space);
            }
            catch (System.Exception)
            {
                return false;
            }
        }
    }

    [HarmonyPatch(typeof(LocalizationManager), "GetLocalizedText", new[] { typeof(string) })]
    internal static class JumpRopeInstructionsPatch
    {
        private static bool Prefix(string key, ref string __result)
        {
            if (!GeneticsPlusPlugin.Enabled.Value || !GeneticsPlusPlugin.JumpRopeSpaceJump.Value) return true;
            if (key != JumpRopeInput.InstructionsKey) return true;
            __result = JumpRopeInput.InstructionsText;
            return false;
        }
    }

    [HarmonyPatch(typeof(Jumprope), "Update")]
    internal static class JumpRopeSpaceJumpPatch
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo replacement = AccessTools.Method(typeof(JumpRopeInput), "GetJumpInput");
            bool replaced = false;
            foreach (CodeInstruction instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Callvirt && instruction.operand is MethodBase called
                    && called.Name == "GetDigitalInput" && called.DeclaringType == typeof(InputManager))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = replacement;
                    replaced = true;
                }
                yield return instruction;
            }
            if (replaced)
                GeneticsPlusPlugin.Log.LogInfo("[JumpRope] Jumprope.Update: Interact jump input replaced with Space bar");
            else
                GeneticsPlusPlugin.Log.LogWarning("[JumpRope] Jumprope.Update: GetDigitalInput call not found; Space bar jump not applied");
        }
    }
}
