using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace BBCR.GeneticsPlus
{
    /// <summary>
    /// "All notebooks collected" darkness + flashlight.
    /// Tile brightness in BBCR comes from CoreGameManager.lightMapTexture: EnvironmentController computes a per-tile
    /// color (LightController.Color) from the placed light sources + standardDarkLevel and writes it to the lightmap
    /// texture through CoreGameManager.UpdateLighting. Once the player has collected all 7 notebooks this controller
    /// intercepts every write to the lightmap and multiplies the color by a brightness level:
    ///   - DarkBrightness outside of the flashlight beam (very dark but visible),
    ///   - up to FlashlightBrightness inside a cone in front of the player (FlashlightRange tiles long,
    ///     FlashlightHalfAngle half angle, with a smooth falloff over distance and angle).
    /// Every frame it recomputes the beam for all tiles and rewrites only the tiles whose beam value changed, so the
    /// beam follows where the player is looking while the rest of the map stays dark.
    /// </summary>
    internal sealed class DarknessController : MonoBehaviour
    {
        internal const int TriggerNotebooks = 7;
        private const float BeamEpsilon = 0.004f;
        private const float TileSize = 10f;
        private const float TileCenter = 5f;

        private static FieldInfo _lightMapField;
        private static DarknessController _instance;
        internal static bool InternalWrite;
        private static bool _errorLogged;

        private EnvironmentController _ec;
        private CoreGameManager _cgm;
        private LightController[,] _lightMap;
        private float[,] _appliedBeam;
        private int _w;
        private int _h;
        private bool _active;
        private int _cacheFrame = -1;
        private Vector3 _playerPos;
        private Vector3 _playerFwd = Vector3.forward;

        private void Awake()
        {
            _instance = this;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void Update()
        {
            try
            {
                if (!GeneticsPlusPlugin.Enabled.Value || !GeneticsPlusPlugin.DarkenAfterNotebooks.Value)
                {
                    Deactivate();
                    return;
                }
                BaseGameManager gm = BaseGameManager.Instance;
                CoreGameManager cgm = CoreGameManager.Instance;
                if (gm == null || cgm == null || gm.FoundNotebooks < TriggerNotebooks)
                {
                    Deactivate();
                    return;
                }
                EnvironmentController ec = gm.Ec;
                if (ec == null)
                {
                    Deactivate();
                    return;
                }
                if (_active && (ec != _ec || cgm != _cgm))
                {
                    // Level swapped while still above the threshold; the old texture is gone, start fresh.
                    Detach();
                }
                if (!_active)
                {
                    Activate(ec, cgm);
                    if (!_active) return;
                }
                CachePlayer(cgm);
                RefreshBeam();
            }
            catch (Exception ex)
            {
                if (!_errorLogged)
                {
                    _errorLogged = true;
                    GeneticsPlusPlugin.Log.LogError("[Darkness] update failed: " + ex);
                }
            }
        }

        private void Activate(EnvironmentController ec, CoreGameManager cgm)
        {
            if (_lightMapField == null)
                _lightMapField = typeof(EnvironmentController).GetField("lightMap", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            LightController[,] map = _lightMapField != null ? _lightMapField.GetValue(ec) as LightController[,] : null;
            if (map == null) return;
            _ec = ec;
            _cgm = cgm;
            _lightMap = map;
            _w = map.GetLength(0);
            _h = map.GetLength(1);
            _appliedBeam = new float[_w, _h];
            for (int x = 0; x < _w; x++)
                for (int z = 0; z < _h; z++)
                    _appliedBeam[x, z] = -1f;
            _cacheFrame = -1;
            _active = true;
            GeneticsPlusPlugin.Log.LogInfo("[Darkness] active at " + TriggerNotebooks + " notebooks (dark=" + GeneticsPlusPlugin.DarkBrightness.Value.ToString("F2") +
                ", flashlight=" + (GeneticsPlusPlugin.FlashlightEnabled.Value ? GeneticsPlusPlugin.FlashlightBrightness.Value.ToString("F2") : "off") +
                ", range=" + GeneticsPlusPlugin.FlashlightRange.Value.ToString("F1") + " tiles, halfAngle=" + GeneticsPlusPlugin.FlashlightHalfAngle.Value.ToString("F0") + " deg)");
        }

        private void Deactivate()
        {
            if (!_active) return;
            CoreGameManager cgm = _cgm;
            LightController[,] map = _lightMap;
            _active = false;
            try
            {
                if (cgm != null && map != null)
                {
                    int w = map.GetLength(0);
                    int h = map.GetLength(1);
                    for (int x = 0; x < w; x++)
                        for (int z = 0; z < h; z++)
                        {
                            LightController lc = map[x, z];
                            if (lc == null) continue;
                            RawWrite(cgm, lc.Color, new IntVector2(x, z));
                        }
                }
            }
            catch (Exception ex)
            {
                GeneticsPlusPlugin.Log.LogError("[Darkness] restore failed: " + ex);
            }
            Detach();
            GeneticsPlusPlugin.Log.LogInfo("[Darkness] inactive (vanilla tile lighting restored)");
        }

        private void Detach()
        {
            _active = false;
            _ec = null;
            _cgm = null;
            _lightMap = null;
            _appliedBeam = null;
            _w = 0;
            _h = 0;
        }

        private void CachePlayer(CoreGameManager cgm)
        {
            int frame = Time.frameCount;
            if (frame == _cacheFrame) return;
            _cacheFrame = frame;
            PlayerManager pm = cgm.GetPlayer(0);
            if (pm == null) return;
            _playerPos = pm.transform.position;
            Vector3 fwd = pm.transform.forward;
            fwd.y = 0f;
            float mag = fwd.magnitude;
            _playerFwd = mag > 0.0001f ? fwd / mag : Vector3.forward;
        }

        private void RefreshBeam()
        {
            float dark = Mathf.Clamp01(GeneticsPlusPlugin.DarkBrightness.Value);
            bool flashlight = GeneticsPlusPlugin.FlashlightEnabled.Value;
            float bright = flashlight ? Mathf.Clamp01(GeneticsPlusPlugin.FlashlightBrightness.Value) : dark;
            for (int x = 0; x < _w; x++)
            {
                for (int z = 0; z < _h; z++)
                {
                    float beam = flashlight ? BeamAt(x, z) : 0f;
                    if (Mathf.Abs(beam - _appliedBeam[x, z]) < BeamEpsilon) continue;
                    _appliedBeam[x, z] = beam;
                    LightController lc = _lightMap[x, z];
                    if (lc == null) continue;
                    Color baseColor = lc.Color;
                    RawWrite(_cgm, Multiply(baseColor, Mathf.Lerp(dark, bright, beam)), new IntVector2(x, z));
                }
            }
        }

        internal static Color TransformVanilla(Color color, IntVector2 pos)
        {
            DarknessController d = _instance;
            if (d == null || !d._active || d._lightMap == null || d._cgm == null) return color;
            try
            {
                d.CachePlayer(d._cgm);
                float beam = d.BeamAt(pos.x, pos.z);
                bool inBounds = pos.x >= 0 && pos.z >= 0 && pos.x < d._w && pos.z < d._h;
                if (inBounds && d._appliedBeam != null) d._appliedBeam[pos.x, pos.z] = beam;
                float dark = Mathf.Clamp01(GeneticsPlusPlugin.DarkBrightness.Value);
                bool flashlight = GeneticsPlusPlugin.FlashlightEnabled.Value;
                float bright = flashlight ? Mathf.Clamp01(GeneticsPlusPlugin.FlashlightBrightness.Value) : dark;
                return Multiply(color, Mathf.Lerp(dark, bright, beam));
            }
            catch (Exception ex)
            {
                if (!_errorLogged)
                {
                    _errorLogged = true;
                    GeneticsPlusPlugin.Log.LogError("[Darkness] transform failed: " + ex);
                }
                return color;
            }
        }

        // 0..1 beam strength at a tile: 1 in the middle of the cone near the player, fading with angle and distance.
        private float BeamAt(int x, int z)
        {
            float range = Mathf.Max(0.5f, GeneticsPlusPlugin.FlashlightRange.Value) * TileSize;
            float halfAngle = Mathf.Clamp(GeneticsPlusPlugin.FlashlightHalfAngle.Value, 1f, 89f);
            float dx = x * TileSize + TileCenter - _playerPos.x;
            float dz = z * TileSize + TileCenter - _playerPos.z;
            float d2 = dx * dx + dz * dz;
            if (d2 >= range * range) return 0f;
            float d = Mathf.Sqrt(d2);
            float ang = 0f;
            if (d > 0.01f)
            {
                float dot = (dx * _playerFwd.x + dz * _playerFwd.z) / d;
                ang = Mathf.Acos(Mathf.Clamp(dot, -1f, 1f)) * Mathf.Rad2Deg;
            }
            float a = 1f - ang / halfAngle;
            if (a <= 0f) return 0f;
            float t = Mathf.Clamp01(a) * Mathf.Clamp01(1f - d / range);
            return t * t * (3f - 2f * t);
        }

        private static Color Multiply(Color c, float level)
        {
            return new Color(c.r * level, c.g * level, c.b * level, c.a);
        }

        private static void RawWrite(CoreGameManager cgm, Color color, IntVector2 pos)
        {
            bool prev = InternalWrite;
            InternalWrite = true;
            try
            {
                cgm.UpdateLighting(color, pos);
            }
            finally
            {
                InternalWrite = prev;
            }
        }
    }

    [HarmonyPatch(typeof(CoreGameManager), "UpdateLighting")]
    internal static class LightingUpdateDarknessPatch
    {
        private static void Prefix(CoreGameManager __instance, ref Color color, IntVector2 pos)
        {
            if (DarknessController.InternalWrite) return;
            color = DarknessController.TransformVanilla(color, pos);
        }
    }
}
