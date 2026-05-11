using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace TakeAllCooked
{
    [BepInPlugin(ModGuid, ModName, ModVersion)]
    public class Plugin : BaseUnityPlugin
    {
        public const string ModGuid = "petri.valheim.takeallcooked";
        public const string ModName = "Take All Cooked";
        public const string ModVersion = "1.0.0";

        internal static ManualLogSource Log;
        private Harmony _harmony;

        internal static ConfigEntry<bool> EnableMod;
        internal static ConfigEntry<bool> DebugLogging;
        internal static ConfigEntry<KeyboardShortcut> TakeAllShortcut;
        internal static ConfigEntry<string> HoverText;

        private void Awake()
        {
            Log = Logger;

            EnableMod = Config.Bind(
                "General",
                "EnableMod",
                true,
                "Enable or disable the mod."
            );

            DebugLogging = Config.Bind(
                "General",
                "DebugLogging",
                false,
                "Enable debug logging."
            );

            TakeAllShortcut = Config.Bind(
                "Controls",
                "TakeAllShortcut",
                new KeyboardShortcut(KeyCode.E, KeyCode.LeftShift),
                "Shortcut used to take all cooked food from the cooking station."
            );

            HoverText = Config.Bind(
                "UI",
                "HoverText",
                "Take all cooked",
                "Text shown in the cooking station hover prompt."
            );

            _harmony = new Harmony(ModGuid);
            _harmony.PatchAll();

            Log.LogInfo($"{ModName} {ModVersion} loaded.");
        }

        private void OnDestroy()
        {
            _harmony?.UnpatchSelf();
        }

        internal static void DebugLog(string message)
        {
            if (DebugLogging?.Value == true)
            {
                Log.LogInfo(message);
            }
        }
    }
}