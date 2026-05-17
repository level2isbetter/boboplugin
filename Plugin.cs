using BepInEx;
using BepInEx.Configuration;
using UnityEngine;
using HarmonyLib;
using BobosWorld;
using System.Collections.Generic;
using System.Reflection.Emit;
using System;
using ECM2.Characters;

namespace BoboPlugin
{
    [BepInPlugin("com.nama.testbobo", "bobo plugin test", "1.0.0")]
    public class boboPlugin : BaseUnityPlugin
    {
        public static ConfigEntry<float> moveSpeed;
        public static ConfigEntry<float> jumpHeight;
        public static ConfigEntry<float> bulkBuyerChance;
        public static ConfigEntry<float> snackMultiplier;
        public static ConfigEntry<int> decayRate;
        public static ConfigEntry<int> statIncreaseRate;
        public static ConfigEntry<bool> noEating;

        private void Awake()
        {
            moveSpeed = Config.Bind(
                "General",
                "MoveSpeed",
                15.0f,
                "玩家的移动速度，默认为15.0f"
            );

            jumpHeight = Config.Bind(
                "General",
                "JumpHeight",
                10.0f,
                "玩家的跳跃高度，默认为10.0f"
            );

            bulkBuyerChance = Config.Bind(
                "General",
                "BulkBuyerChance",
                0.05f,
                "Trait_BulkBuyer的触发概率，默认为0.05f"
            );

            decayRate = Config.Bind(
                "General",
                "DecayRate",
                5,
                "物品衰变率，默认为5"
            );

            statIncreaseRate = Config.Bind(
                "General",
                "StatIncreaseRate",
                2,
                "玩家属性增加率，默认为2"
            );

            noEating = Config.Bind(
                "General",
                "NoEating",
                false,
                "是否禁食，默认为false"
            );

            snackMultiplier = Config.Bind(
                "General",
                "SnackMultiplier",
                1f,
                "零食效果倍数，默认为1f"
            );

            Common.DEFAULT_ITEMDISAPPEARDAYS = decayRate.Value; // 设置物品衰变率
            Common.DEFAULT_STATINCREASERATE = statIncreaseRate.Value; // 设置玩家属性增加率
            Common.DEFAULT_MINSTATUPDATE = (int)((float)Common.DEFAULT_MINSTATUPDATE * snackMultiplier.Value);
            Common.DEFAULT_MAXSTATUPDATE = (int)((float)Common.DEFAULT_MAXSTATUPDATE * snackMultiplier.Value);

            if(noEating.Value)
            {
                Common.NoEatingTodayMod[0] = 0;
                Common.NoEatingTodayMod[1] = 0;
                Common.NoEatingTodayMod[2] = 0;
            }

            var harmony = new Harmony("com.nama.testbobo");
            harmony.PatchAll(); // 直接在这里调用 PatchAll 来应用 bulkBuyerPatch 的补丁

            Logger.LogInfo("bobo plugin");
            Logger.LogInfo($"Move Speed: {moveSpeed.Value}");
            Logger.LogInfo($"Jump Height: {jumpHeight.Value}");
            Logger.LogInfo($"Bulk Buyer Chance: {bulkBuyerChance.Value}");
            Logger.LogInfo($"Decay Rate: {decayRate.Value}");
            Logger.LogInfo($"Stat Increase Rate: {statIncreaseRate.Value}");
            Logger.LogInfo($"No Eating: {noEating.Value}");
        }
    }

    [HarmonyPatch(typeof(Bobo))]
    [HarmonyPatch("UpdateStatPoints")]
    public class foodModPatch
    {
        private static void Prefix(StatModifier sm, bool useCurve, ref float multiplier, bool isSnack)
        {
            if (isSnack)
            {
                multiplier *= boboPlugin.snackMultiplier.Value; // 将零食效果倍数应用到属性增加率上
            }
        }
    }
    
    [HarmonyPatch(typeof(Character), "Update")]
    public class StatPatch
    {
        public static void Postfix(Character __instance)
        {
            __instance.maxWalkSpeed = boboPlugin.moveSpeed.Value; // 将玩家的移动速度设置为20
            __instance.jumpImpulse = boboPlugin.jumpHeight.Value; // 将玩家的跳跃高度设置为15
        }
    }

    [HarmonyPatch(typeof(Trait_BulkBuyer), "Setup")]
    public class bulkBuyerPatch
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            foreach (var instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Ldc_R4 && (float)instruction.operand == 0.05f)
                {
                    instruction.operand = boboPlugin.bulkBuyerChance.Value; // 将购买价格降低到原来的80%
                }
                yield return instruction;
            }
        }
    }
}