using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace BBCR.GeneticsPlus
{
    /// <summary>
    /// Scales Baldi's speed with the collected notebooks.
    /// In vanilla Classic story mode collecting a notebook adds notebookAngerVal and the classic manager
    /// immediately removes it again (net 0), so with the math minigame skipped Baldi's anger never rises and
    /// he stays at the base speed (~5.2 u/s vs the player's 10 walk / 16 sprint). This drives the speed from
    /// the collected notebook count instead:
    ///   - under 2 notebooks: untouched (vanilla);
    ///   - 2 notebooks (the chase starts): ChaseStartSpeedFraction x the player's run speed (default 0.53
    ///     = 8.48 with the vanilla 16 sprint);
    ///   - every further notebook adds the same step (0.544 speed per notebook) up to MaxSpeedFraction x the
    ///     player's run speed at 7 notebooks (default 0.70 = 11.2), linear in between.
    /// The target is converted to the vanilla "anger" that would produce that speed on Baldi's speedCurve and
    /// written into anger + GetAngry(0), so delay/movementPortion (slap cadence) speed up the same way they
    /// do when Baldi is angry. Applied as a postfix to Baldi.GetAngry because GetAngry recomputes speed from
    /// the anger curves.
    /// </summary>
    internal static class BaldiSpeedScaling
    {
        public const int ChaseStartNotebooks = 2;
        public const int MaxNotebooks = 7;
        private const float MinAnger = 0.1f;

        private static FieldInfo _angerField;
        private static FieldInfo _speedField;
        private static FieldInfo _speedCurveField;
        private static bool _recomputing;
        private static int _lastLoggedFound = -1;
        private static float _lastLoggedTarget = -1f;

        public static void Apply(Baldi baldi)
        {
            if (baldi == null || _recomputing) return;
            if (!GeneticsPlusPlugin.Enabled.Value || !GeneticsPlusPlugin.ScaleBaldiSpeed.Value) return;
            try
            {
                BaseGameManager gm = BaseGameManager.Instance;
                if (gm == null) return;
                int found = gm.FoundNotebooks;
                if (found < ChaseStartNotebooks) return;

                float runSpeed = PlayerRunSpeed();
                if (runSpeed <= 0.01f) return;

                float startFraction = GeneticsPlusPlugin.BaldiChaseStartSpeedFraction.Value;
                float maxFraction = GeneticsPlusPlugin.BaldiMaxSpeedFraction.Value;
                float t = Mathf.Clamp01((found - ChaseStartNotebooks) / (float)(MaxNotebooks - ChaseStartNotebooks));
                float target = Mathf.Lerp(startFraction, maxFraction, t) * runSpeed;

                if (_angerField == null) _angerField = typeof(Baldi).GetField("anger", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (_speedField == null) _speedField = typeof(Baldi).GetField("speed", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (_speedCurveField == null) _speedCurveField = typeof(Baldi).GetField("speedCurve", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (_angerField == null || _speedField == null) return;

                AnimationCurve speedCurve = _speedCurveField != null ? _speedCurveField.GetValue(baldi) as AnimationCurve : null;
                float anger = Mathf.Max(MinAnger, CurveInverse(speedCurve, target - baldi.baseSpeed));

                _angerField.SetValue(baldi, anger);
                _recomputing = true;
                try { baldi.GetAngry(0f); }
                finally { _recomputing = false; }
                _speedField.SetValue(baldi, target);

                if (found != _lastLoggedFound || Mathf.Abs(target - _lastLoggedTarget) > 0.001f)
                {
                    _lastLoggedFound = found;
                    _lastLoggedTarget = target;
                    GeneticsPlusPlugin.Log.LogInfo("[BaldiSpeed] notebooks=" + found + " -> speed " + target.ToString("F2") +
                        " (player sprint " + runSpeed.ToString("F2") + ", curve anger " + anger.ToString("F2") + ")");
                }
            }
            catch (Exception ex)
            {
                GeneticsPlusPlugin.Log.LogError("[BaldiSpeed] apply failed: " + ex);
            }
        }

        private static float PlayerRunSpeed()
        {
            CoreGameManager cgm = CoreGameManager.Instance;
            PlayerManager pm = cgm != null ? cgm.GetPlayer(0) : null;
            if (pm == null) return 0f;
            PlayerMovement plm = HarmonyReflection.GetField<PlayerMovement>(pm, "plm");
            return plm != null ? plm.runSpeed : 0f;
        }

        // Time on the (monotonically increasing) curve at which Evaluate(time) == value.
        private static float CurveInverse(AnimationCurve curve, float value)
        {
            if (curve == null || curve.keys == null || curve.keys.Length == 0) return MinAnger;
            float lo = curve.keys[0].time;
            float hi = curve.keys[curve.keys.Length - 1].time;
            if (curve.Evaluate(lo) >= value) return lo;
            if (curve.Evaluate(hi) <= value) return hi;
            for (int i = 0; i < 40; i++)
            {
                float mid = (lo + hi) * 0.5f;
                if (curve.Evaluate(mid) < value) lo = mid; else hi = mid;
            }
            return (lo + hi) * 0.5f;
        }
    }

    [HarmonyPatch(typeof(Baldi), "GetAngry")]
    internal static class BaldiSpeedPatch
    {
        private static void Postfix(Baldi __instance)
        {
            BaldiSpeedScaling.Apply(__instance);
        }
    }
}
