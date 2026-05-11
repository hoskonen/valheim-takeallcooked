using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace TakeAllCooked.Patches
{
    [HarmonyPatch(typeof(CookingStation), nameof(CookingStation.GetHoverText))]
    public static class CookingStationHoverTextPatch
    {
        private static void Postfix(CookingStation __instance, ref string __result)
        {
            if (!Plugin.EnableMod.Value)
            {
                return;
            }

            if (string.IsNullOrEmpty(__result))
            {
                return;
            }

            if (!HasAnyDoneItem(__instance))
            {
                return;
            }

            string shortcutText = GetShortcutDisplayText();

            __result += $"\n[<color=yellow><b>{shortcutText}</b></color>] {Plugin.HoverText.Value}";
        }

        private static bool HasAnyDoneItem(CookingStation station)
        {
            // Reuse the same helper if you already made one in CookingStationInteractPatch.
            // Otherwise, simplest first version:
            return CookingStationInteractPatch.CountDoneSlots(station) > 0;
        }

        private static string GetShortcutDisplayText()
        {
            KeyboardShortcut shortcut = Plugin.TakeAllShortcut.Value;

            if (shortcut.MainKey == KeyCode.None)
            {
                return "Unbound";
            }

            string text = shortcut.MainKey.ToString();

            foreach (KeyCode modifier in shortcut.Modifiers)
            {
                text = $"{modifier}+{text}";
            }

            return text
                .Replace("LeftShift", "LShift")
                .Replace("RightShift", "RShift")
                .Replace("LeftControl", "LCtrl")
                .Replace("RightControl", "RCtrl")
                .Replace("LeftAlt", "LAlt")
                .Replace("RightAlt", "RAlt");
        }
    }
}