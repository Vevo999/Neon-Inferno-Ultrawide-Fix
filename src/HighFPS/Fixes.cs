using System;
using HarmonyLib;
using Assets.Scripts;
using Utility;
using UnityEngine;

namespace NeonInfernoHighFPS
{
    /// A few scripts of the game count drawn frames instead of time, so they run too fast above 60 FPS.
    /// Here they get the pace they have at 60 FPS. Only plain prefixes/postfixes: no game code is rewritten.
    internal static class Fixes
    {
        /// true on 60 frames per second (the frames where the game itself ticked)
        private static bool Pulse { get { if (frame != Time.frameCount) { frame = Time.frameCount; NewFrame(); } return pulse; } }
        private static bool pulse = true; private static int frame = -1;
        private static float lastFixed = -1f, acc;
        private static bool On => Plugin.CfgFixes.Value;
        private static bool Skip => On && !Pulse;
        private static UnityEngine.Random.State held; private static int heldFrame = -1;
        private static bool turning;

        private static void NewFrame()
        {
            if (Time.timeScale > 0.01f) { pulse = Time.fixedTime != lastFixed; lastFixed = Time.fixedTime; acc = 0f; }
            else { acc += Time.unscaledDeltaTime * 60f; pulse = acc >= 1f; if (pulse) acc = Mathf.Min(acc - 1f, 1f); }
        }

        internal static void Apply(Harmony h)
        {
            int n = 0;
            void P(Type t, string m, string pre, string post = null)
            {
                try
                {
                    var o = AccessTools.DeclaredMethod(t, m) ?? throw new MissingMethodException(t.Name, m);
                    h.Patch(o, pre == null ? null : new HarmonyMethod(typeof(Fixes), pre), post == null ? null : new HarmonyMethod(typeof(Fixes), post)); n++;
                }
                catch (Exception e) { Plugin.Log.LogError("Fix " + t.Name + "." + m + ": " + e.Message); }
            }
            foreach (var t in new[] { typeof(S6MCShot5), typeof(LightFadeOut), typeof(B5FloorSpark), typeof(FGPost), typeof(PlayerBullet) }) P(t, "Update", nameof(OnlyOnPulse));
            P(typeof(LaserLine), "Update", null, nameof(LaserPost));
            P(typeof(PlayerBGBullet), "Update", null, nameof(BGBulletPost));
            P(typeof(PlayerBGBulletSpak), "Update", nameof(SpakPre), nameof(SpakPost));
            P(typeof(NYPDWMFlameReflect), "Update", nameof(ReflectPre), nameof(ReflectPost));
            P(typeof(SlomoTarget), "Update", nameof(SlomoPre));
            P(typeof(CameraFollowPoint), "Update", nameof(FollowPre), nameof(FollowPost));
            P(typeof(EnemyBGBullet), "LateUpdate", nameof(EnemyBGPre), nameof(EnemyBGPost));
            P(typeof(BasicEnemyBullet), "Update", nameof(TurnPre), nameof(TurnPost));
            P(typeof(BombTrajectoryLine), "Update", nameof(TurnPre), nameof(TurnPost));
            P(typeof(MathUtil), "TurnAngleDegTest", nameof(TurnAmount));
            P(typeof(RoundCameraPos), "PostPipelineStageCallback", nameof(ShakePre), nameof(ShakePost));
            Plugin.Log.LogInfo("Ajustes de velocidade / speed fixes: " + n + " of 16");
        }

        private static float Frames => Mathf.Min(Time.unscaledDeltaTime * 60f, 1f);

        private static bool OnlyOnPulse() => !Skip;
        private static void LaserPost(LaserLine __instance) { if (Skip && __instance._Parent != null) __instance.animCtr--; }
        private static void BGBulletPost() { if (Skip) PlayerBGBullet.RotationCtr--; }
        private static void SpakPre(PlayerBGBulletSpak __instance, out Color __state) { __state = __instance.glow != null ? __instance.glow.color : default; }
        private static void SpakPost(PlayerBGBulletSpak __instance, Color __state) { if (Skip && __instance.glow != null) __instance.glow.color = __state; }
        private static void ReflectPre(NYPDWMFlameReflect __instance, out float __state) { __state = __instance.alpha; }
        private static void ReflectPost(NYPDWMFlameReflect __instance, float __state) { if (Skip) __instance.alpha = __state; }
        private static void SlomoPre(SlomoTarget __instance) { if (Skip) __instance.rot.z -= 2.5f; }

        // the camera eases to the player by a share per frame: use the share that gives the same path in time
        private static void FollowPre(CameraFollowPoint __instance, out float __state)
        {
            __state = __instance.Blend;
            if (On && __state > 0f && __state < 1f) __instance.Blend = 1f - Mathf.Pow(1f - __state, Mathf.Min(Time.deltaTime * 60f, 1f));
        }
        private static void FollowPost(CameraFollowPoint __instance, float __state) { __instance.Blend = __state; }

        private static void EnemyBGPre(EnemyBGBullet __instance, out bool __state) { __state = __instance.TravelWithCamera; if (Skip) __instance.TravelWithCamera = false; }
        private static void EnemyBGPost(EnemyBGBullet __instance, bool __state) { __instance.TravelWithCamera = __state; }

        // aiming a deflected shot with the stick turned 6 degrees per drawn frame
        private static void TurnPre() { turning = On; }
        private static void TurnPost() { turning = false; }
        private static void TurnAmount(ref float __2) { if (turning && __2 == 6f) __2 *= Frames; }

        // screen shake picks a random offset per drawn frame: keep one offset for each 1/60 s
        private static void ShakePre(out UnityEngine.Random.State? __state)
        {
            __state = null;
            if (!On) return;
            if (Pulse) { if (heldFrame != Time.frameCount) { heldFrame = Time.frameCount; held = UnityEngine.Random.state; } return; }
            if (heldFrame < 0) return;
            __state = UnityEngine.Random.state; UnityEngine.Random.state = held;
        }
        private static void ShakePost(UnityEngine.Random.State? __state) { if (__state.HasValue) UnityEngine.Random.state = __state.Value; }
    }
}
