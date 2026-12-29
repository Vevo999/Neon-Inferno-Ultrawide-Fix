using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonInfernoHighFPS
{
    /// The game calculates its rules 60 times per second (737 scripts count ticks, not seconds), so that rate must stay:
    /// raising it would speed the whole game up. This plugin lets the picture run at the monitor's rate and shows the
    /// in-between position of everything the game only moved 60 times per second.
    [BepInPlugin("community.neoninferno.highfps", "Neon Inferno High FPS", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> CfgSmooth;
        internal static ConfigEntry<string> CfgFps;
        internal static ConfigEntry<bool> CfgFixes;
        internal static ConfigEntry<KeyCode> CfgToggle;

        private void Awake()
        {
            Log = Logger;
            gameObject.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(gameObject);
            CfgSmooth = Config.Bind("HighFPS", "SmoothMotion", true, "Movimento em todos os quadros do monitor. / Motion on every monitor frame.");
            CfgFps = Config.Bind("HighFPS", "FrameRate", "monitor", "monitor = 1 quadro por atualizacao da tela (V-Sync). game = respeita a opcao V-Sync do jogo. Ou um numero, ex.: 144 (sem V-Sync). / monitor = 1 frame per screen refresh, game = the game's own V-Sync option, or a number.");
            CfgFixes = Config.Bind("HighFPS", "SpeedFixes", true, "Corrige efeitos e cenas do jogo que aceleravam acima de 60 FPS. / Fixes effects and scenes that ran too fast above 60 FPS.");
            CfgToggle = Config.Bind("HighFPS", "ToggleKey", KeyCode.F9, "Tecla que liga/desliga o movimento suave, para comparar. / Key that toggles smooth motion.");
            var h = new Harmony("community.neoninferno.highfps");
            Fixes.Apply(h);
            Smooth.Install();
            SceneManager.sceneLoaded += (s, m) => { Smooth.Reset(); Smooth.Install(); };
            CfgFps.SettingChanged += (s, e) => FrameRate();
            FrameRate();
            Log.LogInfo("Neon Inferno High FPS 1.0.0 carregado / loaded");
        }

        private float next;

        private void Update()
        {
            if (CfgToggle.Value != KeyCode.None && UnityInput.Current.GetKeyDown(CfgToggle.Value))
            {
                CfgSmooth.Value = !CfgSmooth.Value;
                Log.LogInfo("SmoothMotion = " + CfgSmooth.Value);
            }
            if (Time.unscaledTime >= next) { next = Time.unscaledTime + 1f; FrameRate(); }
        }

        private static string last;

        internal static void FrameRate()
        {
            string v = (CfgFps.Value ?? "").Trim().ToLowerInvariant();
            int sync = QualitySettings.vSyncCount, cap = -1;
            if (int.TryParse(v, out int n) && n > 0) { sync = 0; cap = Mathf.Max(30, n); }
            else if (v != "game") sync = 1;
            if (QualitySettings.vSyncCount != sync) QualitySettings.vSyncCount = sync;
            if (Application.targetFrameRate != cap) Application.targetFrameRate = cap;
            string now = v + " / " + Screen.currentResolution.refreshRateRatio.value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + " Hz / vsync " + sync;
            if (now != last) { last = now; Log.LogInfo("FrameRate: " + now); }
        }
    }
}
