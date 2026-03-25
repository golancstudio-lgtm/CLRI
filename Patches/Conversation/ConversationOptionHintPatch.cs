using System;
using System.Collections.Generic;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.Core;
using TaleWorlds.GauntletUI.BaseTypes;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade.GauntletUI.Widgets.Conversation;

namespace CLRI.Patches.Conversation
{
    /// <summary>
    /// Makes the tooltip (OptionHint) show when hovering defection-related options even when enabled.
    /// Vanilla only shows the hint when the option is disabled.
    /// </summary>
    [HarmonyPatch(typeof(Widget), "OnHoverBegin")]
    internal static class ConversationOptionHintPatch
    {
        private static readonly HashSet<string> DefectionOptionIds = new HashSet<string>(StringComparer.Ordinal)
        {
            "player_is_requesting_enemy_change_sides",
            "player_is_requesting_neutral_change_sides",
            "player_suggesting_treason"
        };

        /// <summary>
        /// When a button that is the option button of a ConversationOptionListPanel fires HoverBegin,
        /// show the hint for our options even when enabled. We use the panel's index to look up CurOptions and HintText.
        /// </summary>
        private static void Postfix(Widget __instance)
        {
            if (__instance is ButtonWidget buttonWidget)
            {
                try
                {
                    var panel = buttonWidget?.ParentWidget;
                    if (panel == null || panel.GetType() != typeof(ConversationOptionListPanel))
                        return;

                    var listPanel = panel.ParentWidget;
                    if (listPanel == null)
                        return;

                    int index = listPanel.GetChildIndex(panel);
                    var curOptions = Campaign.Current?.ConversationManager?.CurOptions;
                    if (curOptions == null || index < 0 || index >= curOptions.Count)
                        return;

                    ConversationSentenceOption option = curOptions[index];
                    if (!DefectionOptionIds.Contains(option.Id))
                        return;

                    if (option.HintText == null || TaleWorlds.Localization.TextObject.IsNullOrEmpty(option.HintText))
                        return;

                    MBInformationManager.ShowHint(option.HintText.ToString());
                }
                catch
                {
                    // ignore campaign/UI errors
                }
            }
        }
    }
}
