using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace TakeAllCooked.Patches
{
    [HarmonyPatch(typeof(CookingStation), nameof(CookingStation.Interact))]
    public static class CookingStationInteractPatch
    {
        private static readonly FieldInfo NViewField =
            typeof(CookingStation).GetField("m_nview", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly MethodInfo GetSlotMethod =
            typeof(CookingStation).GetMethod("GetSlot", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly MethodInfo IsItemDoneMethod =
            typeof(CookingStation).GetMethod("IsItemDone", BindingFlags.Instance | BindingFlags.NonPublic);

        private static bool Prefix(CookingStation __instance, Humanoid user, bool hold, bool alt, ref bool __result)
        {
            if (!Plugin.EnableMod.Value)
            {
                return true;
            }

            if (hold || user == null)
            {
                return true;
            }

            if (!Plugin.TakeAllShortcut.Value.IsPressed())
            {
                return true;
            }

            int doneSlots = CountDoneSlots(__instance);

            if (doneSlots <= 0)
            {
                Plugin.DebugLog("TakeAllCooked: no cooked items found, allowing vanilla interaction.");
                return true;
            }

            int removedSlots = TakeAllDoneItems(__instance, user, doneSlots);

            Plugin.DebugLog($"TakeAllCooked: removed {removedSlots} cooked slot(s).");

            __result = removedSlots > 0;
            return false;
        }

        internal static int CountDoneSlots(CookingStation station)
        {
            if (station?.m_slots == null || GetSlotMethod == null || IsItemDoneMethod == null)
            {
                return 0;
            }

            int count = 0;

            for (int slot = 0; slot < station.m_slots.Length; slot++)
            {
                SlotData slotData = GetSlot(station, slot);

                if (string.IsNullOrEmpty(slotData.ItemName))
                {
                    continue;
                }

                if (IsItemDone(station, slotData.ItemName))
                {
                    count++;
                }
            }

            return count;
        }

        internal static int TakeAllDoneItems(CookingStation station, Humanoid user, int readySlots)
        {
            ZNetView nview = NViewField?.GetValue(station) as ZNetView;

            if (nview == null || !nview.IsValid())
            {
                Plugin.DebugLog("TakeAllCooked: missing or invalid ZNetView.");
                return 0;
            }

            int removed = 0;

            for (int i = 0; i < readySlots; i++)
            {
                int amount = GetPickupAmount(station);

                nview.InvokeRPC("RPC_RemoveDoneItem", new object[]
                {
                    user.transform.position,
                    amount
                });

                removed++;
            }

            return removed;
        }

        private static int GetPickupAmount(CookingStation station)
        {
            Player player = Player.m_localPlayer;

            if (player == null)
            {
                return 1;
            }

            player.RaiseSkill(Skills.SkillType.Cooking, 0.6f);

            int amount = 1;

            if (InventoryGui.instance == null)
            {
                return amount;
            }

            float skillFactor = player.GetSkillFactor(Skills.SkillType.Cooking);
            float bonusChance = skillFactor * InventoryGui.instance.m_craftBonusChance;

            if (UnityEngine.Random.value < bonusChance)
            {
                amount += InventoryGui.instance.m_craftBonusAmount;

                DamageText.instance?.ShowText(
                    DamageText.TextType.Bonus,
                    station.transform.position + Vector3.up,
                    "+" + InventoryGui.instance.m_craftBonusAmount,
                    true
                );

                InventoryGui.instance.m_craftBonusEffect.Create(
                    station.transform.position,
                    Quaternion.identity,
                    null,
                    1f,
                    -1
                );

                Plugin.DebugLog("TakeAllCooked: bonus food cooking station!");
            }

            return amount;
        }

        private static SlotData GetSlot(CookingStation station, int slot)
        {
            object[] args =
            {
                slot,
                null,
                0f,
                null
            };

            GetSlotMethod.Invoke(station, args);

            return new SlotData
            {
                ItemName = args[1] as string ?? string.Empty,
                CookedTime = args[2] is float cookedTime ? cookedTime : 0f,
                Status = args[3]
            };
        }

        private static bool IsItemDone(CookingStation station, string itemName)
        {
            object result = IsItemDoneMethod.Invoke(station, new object[] { itemName });
            return result is bool done && done;
        }

        private static bool IsBurntItem(CookingStation station, string itemName)
        {
            ItemDrop burntItem = station.m_overCookedItem;
            return burntItem != null && itemName == burntItem.name;
        }

        private sealed class SlotData
        {
            public string ItemName;
            public float CookedTime;
            public object Status;
        }
    }
}