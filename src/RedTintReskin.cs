using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace BBCR.GeneticsPlus
{
    /// <summary>
    /// Removes the red tint that builds up after all notebooks are collected.
    /// Vanilla ClassicGameManager.ElevatorClosed recolors the lighting red as elevators close during the exit
    /// sequence:
    ///   - 1st closed elevator: every light tile with lightStrength &lt;= 1 gets lightColor = red + SetLight(true),
    ///     the _SkyboxColor shader global is set to red, and ClassicBaseManager.LightChanger starts recoloring the
    ///     remaining (strong) lights red one by one - that slow sweep is the red tint that "builds up";
    ///   - 3rd closed elevator: standardDarkLevel is set to dark red and the lights start flickering.
    /// The patch snapshots the affected lighting state before the vanilla method runs and restores it right after,
    /// and LightChanger is turned into an empty coroutine so the red sweep never runs.
    /// </summary>
    internal static class RedTintSuppression
    {
        private static FieldInfo _elevatorsClosedField;
        private static FieldInfo _flickerLightsField;

        private static bool _hasSnapshot;
        private static int _branch;
        private static Color _skyboxColor;
        private static Color _standardDarkLevel;
        private static bool _flickerLights;
        private static List<TileController> _tiles;
        private static Color[] _tileColors;
        private static bool[] _tileOn;

        private static bool Wanted
        {
            get { return GeneticsPlusPlugin.Enabled.Value && GeneticsPlusPlugin.RemoveEndingRedTint.Value; }
        }

        public static void Before(ClassicGameManager gm)
        {
            _hasSnapshot = false;
            if (!Wanted || gm == null) return;
            try
            {
                if (_elevatorsClosedField == null)
                    _elevatorsClosedField = typeof(BaseGameManager).GetField("elevatorsClosed", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (_elevatorsClosedField == null) return;
                int closed = (int)_elevatorsClosedField.GetValue(gm);
                if (closed != 1 && closed != 3) return;
                EnvironmentController ec = gm.Ec;
                if (ec == null) return;
                _branch = closed;
                if (closed == 1)
                {
                    _skyboxColor = Shader.GetGlobalColor("_SkyboxColor");
                    _tiles = new List<TileController>(ec.lights);
                    _tileColors = new Color[_tiles.Count];
                    _tileOn = new bool[_tiles.Count];
                    for (int i = 0; i < _tiles.Count; i++)
                    {
                        _tileColors[i] = _tiles[i].lightColor;
                        _tileOn[i] = _tiles[i].lightOn;
                    }
                }
                else
                {
                    _standardDarkLevel = ec.standardDarkLevel;
                    if (_flickerLightsField == null)
                        _flickerLightsField = typeof(EnvironmentController).GetField("flickerLights", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    _flickerLights = _flickerLightsField != null && (bool)_flickerLightsField.GetValue(ec);
                }
                _hasSnapshot = true;
            }
            catch (Exception ex)
            {
                _hasSnapshot = false;
                GeneticsPlusPlugin.Log.LogError("[RedTint] snapshot failed: " + ex);
            }
        }

        public static void After(ClassicGameManager gm)
        {
            if (!_hasSnapshot) return;
            _hasSnapshot = false;
            try
            {
                EnvironmentController ec = gm != null ? gm.Ec : null;
                if (ec == null) return;
                if (_branch == 1)
                {
                    Shader.SetGlobalColor("_SkyboxColor", _skyboxColor);
                    if (_tiles != null)
                    {
                        for (int i = 0; i < _tiles.Count; i++)
                        {
                            TileController tile = _tiles[i];
                            if (tile == null) continue;
                            if (tile.lightColor == _tileColors[i] && tile.lightOn == _tileOn[i]) continue;
                            tile.lightColor = _tileColors[i];
                            ec.SetLight(_tileOn[i], tile);
                        }
                    }
                    GeneticsPlusPlugin.Log.LogInfo("[RedTint] elevator 1 red light/skybox changes reverted");
                }
                else if (_branch == 3)
                {
                    ec.standardDarkLevel = _standardDarkLevel;
                    bool flickering = _flickerLightsField != null && (bool)_flickerLightsField.GetValue(ec);
                    // FlickerLights(false) also re-lights every light, which refreshes the lightmap under the restored dark level.
                    if (!_flickerLights && flickering) ec.FlickerLights(false);
                    else if (_flickerLights && !flickering) ec.FlickerLights(true);
                    GeneticsPlusPlugin.Log.LogInfo("[RedTint] elevator 3 red dark level / flicker reverted");
                }
            }
            catch (Exception ex)
            {
                GeneticsPlusPlugin.Log.LogError("[RedTint] restore failed: " + ex);
            }
        }
    }

    [HarmonyPatch(typeof(ClassicGameManager), "ElevatorClosed")]
    internal static class ElevatorClosedRedTintPatch
    {
        private static void Prefix(ClassicGameManager __instance)
        {
            RedTintSuppression.Before(__instance);
        }

        private static void Postfix(ClassicGameManager __instance)
        {
            RedTintSuppression.After(__instance);
        }
    }

    [HarmonyPatch(typeof(ClassicBaseManager), "LightChanger")]
    internal static class EndingLightChangerPatch
    {
        private static bool Prefix(ref IEnumerator __result)
        {
            if (!GeneticsPlusPlugin.Enabled.Value || !GeneticsPlusPlugin.RemoveEndingRedTint.Value) return true;
            // Only the classic story/demo managers get the red-tint removal; other modes keep the vanilla sweep.
            if (!(BaseGameManager.Instance is ClassicGameManager)) return true;
            __result = new EmptyRoutine();
            return false;
        }
    }

    internal sealed class EmptyRoutine : IEnumerator
    {
        public object Current
        {
            get { return null; }
        }

        public bool MoveNext()
        {
            return false;
        }

        public void Reset()
        {
        }
    }
}
