using System.Collections.Generic;
using Assets.Scripts;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace NeonInfernoUltrawide
{
    [HarmonyPatch(typeof(IntegerScaling))]
    internal static class PatchScaling
    {
        private static bool applied;
        [HarmonyPatch("Update"), HarmonyPrefix]
        private static bool Update(IntegerScaling __instance, CanvasScaler ___scaler, RectTransform ___rawImage, RectTransform ___whiteFade)
        {
            if (___rawImage == null || ___scaler == null) return true;
            Fit(___rawImage, View.Width); if (___whiteFade != null) Fit(___whiteFade, View.Full);
            SideFill.Screen(___rawImage);
            if (View.Full <= View.BaseWidth) { if (applied) { applied = false; ___scaler.matchWidthOrHeight = 0f; } return true; }
            applied = true;
            var g = GameSettings.Data;
            bool integer = g != null && g.IntegerScale;
            ___scaler.enabled = true;
            ___rawImage.localScale = Vector3.one;
            ___scaler.referencePixelsPerUnit = 1f;
            if (integer)
            {
                ___scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
                ___scaler.scaleFactor = Mathf.Max(1, Mathf.Min((Screen.width + View.Full / 2) / View.Full, Screen.height / 240));
            }
            else
            {
                ___scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                ___scaler.referenceResolution = new Vector2(View.Full, 240f);
                float have = (float)Screen.width / Screen.height, want = View.Full / 240f;
                bool full = Mathf.Abs(have - want) < 0.02f;     // sobra de 1-2 px: preenche a altura toda
                ___scaler.screenMatchMode = full ? CanvasScaler.ScreenMatchMode.MatchWidthOrHeight : CanvasScaler.ScreenMatchMode.Expand;
                ___scaler.matchWidthOrHeight = 1f;
            }
            Shader.SetGlobalInteger("_GlobalIntegerScale", integer ? 1 : 0);
            return false;
        }

        private static void Fit(RectTransform r, int width)
        {
            if (Mathf.Abs(r.rect.height - 240f) > 1f && Mathf.Abs(r.rect.width - width) < 1f) return;
            if (Mathf.Abs(r.rect.width - width) > 0.5f) r.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        }
    }

    [HarmonyPatch(typeof(ObjectUtil))]
    internal static class PatchObjectUtil
    {
        [HarmonyPatch("IsPointOnscreen"), HarmonyPrefix]
        private static bool IsPointOnscreen(Vector3 pt, float fuzz, Camera cam, ref bool __result)
        {
            if (!View.Wide) return true;
            var g = ObjectUtil.GetCamera();
            if (g == null || (cam != null && cam != g)) return true;
            var c = g.transform.position; float f = fuzz * 0.5f / 60f;
            __result = pt.x >= c.x - View.LeftReach() - f && pt.x <= c.x + View.RightReach() + f && pt.y >= c.y - 2f - f && pt.y <= c.y + 2f + f;
            return false;
        }

        [HarmonyPatch("ClampWithinScreenBounds"), HarmonyPrefix]
        private static bool Clamp(Vector3 input, float leeway, ref Vector3 __result)
        {
            if (!View.Wide) return true;
            var c = ObjectUtil.GetCameraPosition(); float l = leeway / 60f;
            __result = new Vector3(Mathf.Clamp(input.x, c.x - View.LeftReach() + l, c.x + View.RightReach() - l), Mathf.Clamp(input.y, c.y - 2f + l, c.y + 2f - l), input.z);
            return false;
        }
    }

    internal static class PatchMisc
    {
        [HarmonyPatch(typeof(NightClubCrowd), "CreateRandomCivilian"), HarmonyPrefix]
        private static void Crowd(ref float x, bool? direction) { if (direction.HasValue) x = View.Edge(x); }

        // flying trucks wait right beside the 16:9 frame: start them outside the wide one and let them catch up
        private static readonly Dictionary<PangaeaTransport, float> behind = new Dictionary<PangaeaTransport, float>();
        [HarmonyPatch(typeof(PangaeaTransport), "Start"), HarmonyPostfix]
        private static void Truck(PangaeaTransport __instance)
        {
            if (!View.Wide) return;
            float d = View.RightReach() - View.BaseHalf;
            if (__instance.x < ObjectUtil.GetCameraX() + View.BaseHalf || d <= 0f) return;
            __instance.x += d; behind[__instance] = d;
        }
        [HarmonyPatch(typeof(PangaeaTransport), "FixedUpdate"), HarmonyPostfix]
        private static void Truck2(PangaeaTransport __instance)
        {
            if (!GameSettings.UpdateFrame || !behind.TryGetValue(__instance, out var d)) return;
            if (d <= 0f || __instance.Hspd >= 0f) { behind.Remove(__instance); return; }
            __instance.hspeed = __instance.Hspd - 1.5f; behind[__instance] = d - 1.5f * Time.fixedDeltaTime;
        }

        // depth comes from the scenery's mesh, which can end at the 16:9 frame: beyond it use the nearest depth it has,
        // or people out there would stand on another plane than the shots
        [HarmonyPatch(typeof(DynamicZPositioning), "FixedUpdate"), HarmonyPrefix]
        private static bool Depth(DynamicZPositioning __instance)
        {
            if (!View.Wide || !GameSettings.UpdateFrame) return true;
            var t = __instance.transform; var p = t.position; float cam = ObjectUtil.GetCameraX(), dx = p.x - cam;
            if (Mathf.Abs(dx) < View.BaseHalf - 0.1f || Mathf.Abs(dx) > 12f) return true;
            bool old = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
            try
            {
                if (!Physics.Raycast(p, Vector3.down, out var a, 40f, 384) || !a.collider.TryGetComponent<MeshColliderReference>(out _)) return true;
                for (float d = 0f; d < Mathf.Abs(dx); d += 0.25f)
                    if (Physics.Raycast(a.point + new Vector3(-Mathf.Sign(dx) * d, 0f, 1f), Vector3.back, out var b, 40f, 8))
                    {
                        p.z = b.point.z + __instance.Offset;
                        t.position = __instance.Snap ? p : Vector3.MoveTowards(t.position, p, 0.05f);
                        return false;
                    }
                return true;
            }
            finally { Physics.queriesHitBackfaces = old; }
        }

        // waves placed around the middle of the frame: open them out to the wide one
        [HarmonyPatch(typeof(NYPDGunnerDrone), "Start"), HarmonyPrefix]
        private static void DroneFG(NYPDGunnerDrone __instance) { if (!__instance.WaitUntilOnscreen) __instance.FirePosition.x = View.SpreadX(__instance.FirePosition.x); }
        [HarmonyPatch(typeof(NYPDCarrierDrone), "Start"), HarmonyPrefix]
        private static void Carrier(NYPDCarrierDrone __instance) { if (!__instance.WaitUntilOnscreen) __instance.DropPosition.x = View.SpreadX(__instance.DropPosition.x); }
        [HarmonyPatch(typeof(NYPDGunnerDroneBG), "Start"), HarmonyPrefix]
        private static void DroneBG(NYPDGunnerDroneBG __instance) { if (!__instance.AttackBG && __instance.CameraRelative) Open(__instance.transform); }
        [HarmonyPatch(typeof(PoliceOfficerBG), "Start"), HarmonyPrefix]
        private static void OfficerBG(PoliceOfficerBG __instance) { if (__instance.Entrance == PoliceOfficerBG.EntranceType.FlyFromSide) Open(__instance.transform); }
        [HarmonyPatch(typeof(PoliceOfficer), "Start"), HarmonyPrefix]
        private static void Officer(PoliceOfficer __instance)
        {
            if (__instance.entrance != PoliceOfficer.Entrance.PoliceEscape_AerialEntrance) return;
            Open(__instance.transform); __instance.EntranceTargetPos.x = View.SpreadX(__instance.EntranceTargetPos.x);
        }
        // gunman who rolls in along a high ledge of the fog stage: at frames so wide that no ledge is drawn at the border, he jumps in on the floor
        [HarmonyPatch(typeof(YakuzaGunmanBG), "Start"), HarmonyPrefix]
        private static void Ledge(YakuzaGunmanBG __instance)
        {
            var g = __instance; if (!View.Wide || !g.UseBGPhysics || g.appear != YakuzaGunmanBG.Appearance.RollOnscreen) return;
            var stage = Object.FindAnyObjectByType<CMFogStageController>(); if (stage == null || stage.FloorRefPoint == null) return;
            var p = g.transform.position; var b = View.CameraBounds(); if (!b.HasValue) return;
            p.x = b.Value.center.x + (g.AppearFromLeft ? -View.LeftReach() - 0.2f : View.RightReach() + 0.2f);
            var under = BGPlatform.PsuedoRaycastDown(p); if (under != null && p.y - under.Top() < 1f) return;
            g.appear = YakuzaGunmanBG.Appearance.JumpOnscreen; p.y = stage.FloorRefPoint.transform.position.y; g.transform.position = p;
        }
        [HarmonyPatch(typeof(WarningUI), "Start"), HarmonyPrefix]
        private static void Warning(WarningUI __instance) { Open(__instance.transform); }
        private static void Open(Transform t) { var p = t.position; p.x = View.SpreadX(p.x); t.position = p; }

        // policeman or gunman who took aim in view and was then left outside the wide frame: no shot out of nowhere
        [HarmonyPatch(typeof(BasicEnemyBullet), "OnEnable"), HarmonyPostfix]
        private static void Unseen(BasicEnemyBullet __instance)
        {
            if (!View.Wide) return;
            try
            {
                float cam = ObjectUtil.GetCameraX(); var p = __instance.transform.position; float x = p.x - cam;
                if (x >= -View.LeftReach() - 0.05f && x <= View.RightReach() + 0.05f) return;
                foreach (var e in Object.FindObjectsByType<StandardGameObject>(FindObjectsSortMode.None))
                {
                    if (!(e is PoliceOfficer || e is YakuzaGunman)) continue;
                    var q = e.transform.position; float ex = q.x - cam;
                    if (((Vector2)(q - p)).sqrMagnitude < 1.7f && (ex < -View.LeftReach() || ex > View.RightReach())) { Object.Destroy(__instance.gameObject); return; }
                }
            }
            catch (System.Exception e) { View.Fail(e); }
        }

        // janela: no modo janela o jogo so abria em 16:9; usa a proporcao do monitor
        [HarmonyPatch(typeof(GameSettingsSave), "RefreshWindow"), HarmonyPostfix]
        private static void Window(GameSettingsSave __instance)
        {
            if (__instance.Fullscreen || !Plugin.CfgEnabled.Value) return;
            float a = (float)Display.main.systemWidth / Mathf.Max(1, Display.main.systemHeight);
            if (a < 1.8f) return;
            int h = 240 * __instance.WindowMult, w = Mathf.RoundToInt(h * a);
            Screen.SetResolution(w, h, false);
        }
    }
}
