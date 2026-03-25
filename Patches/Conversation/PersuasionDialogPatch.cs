using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.Localization;
using CLRI.Helpers;

namespace CLRI.Patches.Conversation
{
    [HarmonyPatch(typeof(LordDefectionCampaignBehavior), "AddLordDefectionPersuasionOptions")]
    internal static class PersuasionDialogPatch
    {
        /// <summary>Option IDs we enhance with defection chance text and tooltip.</summary>
        private static readonly HashSet<string> DefectionOptionIds = new HashSet<string>(StringComparer.Ordinal)
        {
            "player_is_requesting_enemy_change_sides",
            "player_is_requesting_neutral_change_sides",
            "player_suggesting_treason"
        };

        /// <summary>Global text variable name for overall defection chance; updated in GetDefectionTooltip so option text resolves at display time.</summary>
        private const string DefectionOverallVariableName = "CLRI_DEFECTION_OVERALL";

        private static readonly MethodInfo _getTooltipMethod = AccessTools.Method(
            typeof(PersuasionDialogPatch),
            nameof(GetDefectionTooltip));
#pragma warning disable BHA0003 // Type from game assembly (nested delegate)
        private static readonly ConstructorInfo _onClickableCtor = AccessTools.Constructor(
            typeof(ConversationSentence.OnClickableConditionDelegate),
            new[] { typeof(object), typeof(IntPtr) });
#pragma warning restore BHA0003

        /// <summary>
        /// Called when the game evaluates a defection option. Updates the global text variable for overall defection chance
        /// and sets the tooltip (HintText) for the hover hint.
        /// </summary>
        private static bool GetDefectionTooltip(out TextObject explanation)
        {
            var lord = Hero.OneToOneConversationHero;
            if (lord != lord.Clan?.Leader)
            {
                MBTextManager.SetTextVariable(DefectionOverallVariableName, "");
                explanation = new TextObject("");
                return true;
            }
            var overall = DefectionPersuasionStrengthCalculator.GetOverallDefectionChanceText(lord);
            MBTextManager.SetTextVariable(DefectionOverallVariableName, new TextObject($"({overall})") ?? new TextObject(""));

            explanation = DefectionPersuasionStrengthCalculator.GetDefectionChanceTooltip(lord)
                ?? new TextObject("");
            return true; // option stays clickable; hint is shown via ConversationOptionHintPatch when enabled
        }

        [HarmonyTranspiler]
        internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = instructions.ToList();

            // First pass: find each AddPlayerLine we care about (callvirt index j, text index). Do not modify yet.
            var patches = new List<(int callvirtIndex, int textIndex, string id)>();
            for (var j = 0; j < codes.Count; j++)
            {
                if (codes[j].opcode != OpCodes.Callvirt || codes[j].operand is not MethodInfo mi)
                    continue;
                if (!string.Equals(mi.Name, nameof(CampaignGameStarter.AddPlayerLine), StringComparison.Ordinal) ||
                    mi.GetParameters().Length != 9)
                    continue;

                string? id = null;
                int textIndex = -1;
                if (j >= 11 && codes[j - 11].opcode == OpCodes.Ldstr && codes[j - 11].operand is string id11 && DefectionOptionIds.Contains(id11))
                {
                    id = id11;
                    textIndex = j - 8;
                }
                else if (j >= 13 && codes[j - 13].opcode == OpCodes.Ldstr && codes[j - 13].operand is string id13 && DefectionOptionIds.Contains(id13))
                {
                    id = id13;
                    textIndex = j - 10;
                }

                if (id == null || textIndex < 0 || codes[textIndex].opcode != OpCodes.Ldstr)
                    continue;

                patches.Add((j, textIndex, id));
            }

            if (patches.Count != DefectionOptionIds.Count)
            {
                var found = new HashSet<string>(patches.Select(p => p.id), StringComparer.Ordinal);
                var missing = DefectionOptionIds.First(id => !found.Contains(id));
                throw new InvalidOperationException($"Transpiler could not find AddPlayerLine for '{missing}'.");
            }

            // Second pass: apply patches from highest index to lowest so we don't shift indices we still need.
            var insert = new[]
            {
                new CodeInstruction(OpCodes.Ldnull),
                new CodeInstruction(OpCodes.Ldftn, _getTooltipMethod),
                new CodeInstruction(OpCodes.Newobj, _onClickableCtor)
            };

            foreach (var (callvirtIndex, textIndex, id) in patches.OrderByDescending(p => p.callvirtIndex))
            {
                var textInstruction = codes[textIndex];
                var originalText = textInstruction.operand as string ?? "";
                textInstruction.operand = originalText + " {" + DefectionOverallVariableName + "}";

                int clickableSlot = callvirtIndex - 2;
                codes.RemoveAt(clickableSlot);
                foreach (var ins in insert.Reverse())
                    codes.Insert(clickableSlot, ins);
            }

            return codes;
        }
    }
}
