using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace BBCR.GeneticsPlus
{
    /// <summary>
    /// Shakes the screen during the last second of the all-seven-notebooks voice clip.
    /// VoiceOverridePatch arms it with the clip when the reskinned all-notebooks clip is handed to
    /// AudioManager.PlaySingle (GetLocalizedAudioClip is called right before PlayOneShot, so Time.time is the
    /// playback start). GameCameraLateUpdatePatch then writes an offset onto GameCamera.camCom (the main
    /// first-person camera) every frame the clip is in its final second. The offset is applied on top of
    /// camCom's original local position, which the game never changes, so it never accumulates; it also works
    /// in authentic mode, where GameCamera.LateUpdate renders camCom manually into its texture (the offset set
    /// by the postfix is picked up by the next frame's render). Scaled time (Time.time) keeps the timer in
    /// sync with the audio: pausing sets Time.timeScale = 0 and AudioListener.pause together.
    /// </summary>
    internal static class ScreenShake
    {
        private const float TailSeconds = 1f;      // the shake covers the last second of the clip
        private const float FadeIn = 0.08f;        // short ramp at the start of the window
        private const float Amplitude = 0.45f;     // world units along the view camera's screen-space right/up axes

        private const float Frequency = 24f;
        private static FieldInfo _viewField;
        private static bool _armed;
        private static float _startTime;
        private static float _clipLength;
        private static string _clipName;
        private static bool _startedLogged;
        private static readonly List<Camera> _shifted = new List<Camera>();
        private static readonly Dictionary<Camera, Vector3> _baseLocalPositions = new Dictionary<Camera, Vector3>();
#if DEBUG_VIEW
        private static int _debugFrames;
        private static float _debugMaxOffset;
#endif

        public static bool Armed => _armed;

        public static void Begin(AudioClip clip)
        {
            if (clip == null) return;
            Restore();
            _armed = true;
            _startTime = Time.time;
            _clipLength = clip.length;
            _clipName = clip.name;
            _startedLogged = false;
#if DEBUG_VIEW
            _debugFrames = 0;
            _debugMaxOffset = 0f;
#endif
            GeneticsPlusPlugin.Log.LogInfo($"[ScreenShake] armed for '{clip.name}' ({clip.length:F2}s): shakes the screen during its last {TailSeconds:F2}s");
        }

        // Called from the GameCamera.LateUpdate postfix, after the game has positioned the camera rig this frame.
        public static void Apply(GameCamera gameCamera)
        {
            if (gameCamera == null) return;
            if (!_armed || !GeneticsPlusPlugin.Enabled.Value || !GeneticsPlusPlugin.ReskinAllNotebooks.Value)
            {
                Restore();
                return;
            }
            float elapsed = Time.time - _startTime;
            float windowStart = _clipLength - TailSeconds;
            if (elapsed < windowStart)
            {
                Restore();
                return;
            }
            if (elapsed >= _clipLength)
            {
                Stop(elapsed);
                return;
            }
            if (!_startedLogged)
            {
                _startedLogged = true;
                GeneticsPlusPlugin.Log.LogInfo($"[ScreenShake] started at {elapsed:F2}s of '{_clipName}' (final {Mathf.Min(TailSeconds, _clipLength - windowStart):F2}s of the clip)");
            }

            float t = elapsed - windowStart;
            float ramp = FadeIn > 0f ? Mathf.Clamp01(t / FadeIn) : 1f;
            float noiseTime = Time.time * Frequency;
            float nx = Mathf.PerlinNoise(noiseTime, 0.37f) * 2f - 1f;
            float ny = Mathf.PerlinNoise(0.71f, noiseTime) * 2f - 1f;
            // camCom local axes are the screen axes: the rig sits at the player position and keeps the player's
            // yaw, and camCom itself has no local rotation, so local x = screen right and local y = screen up.
            Vector3 offset = new Vector3(nx, ny, 0f) * (Amplitude * ramp);

            if (_viewField == null) _viewField = AccessTools.Field(typeof(GameCamera), "camCom");
            Camera view = _viewField != null ? _viewField.GetValue(gameCamera) as Camera : null;
            if (view == null) return;
            Vector3 basePosition;
            if (!_baseLocalPositions.TryGetValue(view, out basePosition))
            {
                basePosition = view.transform.localPosition;
                _baseLocalPositions[view] = basePosition;
            }
            view.transform.localPosition = basePosition + offset;
            if (!_shifted.Contains(view)) _shifted.Add(view);
#if DEBUG_VIEW
            if (_debugFrames == 0)
                GeneticsPlusPlugin.Log.LogInfo("[ScreenShake] debug: camCom '" + view.name + "' parent=" + (view.transform.parent != null ? view.transform.parent.name : "null")
                    + " baseLocal=" + basePosition.ToString("F2") + " baseWorld=" + (view.transform.position - offset).ToString("F2") + " firstOffset=" + offset.ToString("F3"));
            _debugFrames++;
            float magnitude = offset.magnitude;
            if (magnitude > _debugMaxOffset) _debugMaxOffset = magnitude;
#endif
        }

        private static void Restore()
        {
            for (int i = 0; i < _shifted.Count; i++)
            {
                Camera view = _shifted[i];
                Vector3 basePosition;
                if (view != null && _baseLocalPositions.TryGetValue(view, out basePosition))
                    view.transform.localPosition = basePosition;
            }
            _shifted.Clear();
        }

        private static void Stop(float elapsed)
        {
            Restore();
            _armed = false;
            GeneticsPlusPlugin.Log.LogInfo($"[ScreenShake] finished for '{_clipName}' at {elapsed:F2}s"
#if DEBUG_VIEW
                + $" (frames={_debugFrames}, maxOffset={_debugMaxOffset:F3})"
#endif
            );
        }
    }

    /// <summary>
    /// Postfix on GameCamera.LateUpdate: after the game has positioned the camera rig, the shake offset is
    /// written onto the world camera's local position (GameCamera.camCom).
    /// </summary>
    [HarmonyPatch(typeof(GameCamera), "LateUpdate")]
    internal static class GameCameraLateUpdatePatch
    {
        private static void Postfix(GameCamera __instance)
        {
            ScreenShake.Apply(__instance);
        }
    }
}
