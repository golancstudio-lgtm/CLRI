using CLRI.Helpers;
using HarmonyLib;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.GauntletUI;
using TaleWorlds.GauntletUI.BaseTypes;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade.GauntletUI.Widgets;

namespace CLRI.Patches.Encyclopedia
{
#pragma warning disable BHA0001 // Harmony analyzer: class-level [HarmonyPatch(typeof(Widget))] + string method names — intentional for runtime patch binding
    /// <summary>
    /// Encyclopedia Clan page uses a stats grid item template without HintWidget and its brush can be overwritten
    /// by later-loaded resources. We handle both:
    /// - ensure our defection value line uses a brush that contains CLRI inline styles
    /// - show the defection tooltip on hover
    /// </summary>
    [HarmonyPatch(typeof(Widget))]
    internal static class EncyclopediaDefectionUiPatch
    {
        private const string EncyclopediaValueBrushName = "Encyclopedia.Stat.ValueText";
        private const string ClriEncyclopediaValueBrushName = "CLRI.Encyclopedia.Stat.ValueText";
        private const string ClriStyleMarker = "CLRI.Defection.";
        private const string DefectionDefinitionSubstring = "Defection chance";

        internal static Hero? LastEncyclopediaClanLeader { get; set; }
        internal static string LastUnknownHintText { get; set; } = string.Empty;

        [HarmonyPostfix]
        [HarmonyPatch("OnLateUpdate")]
        private static void Postfix_OnLateUpdate(Widget __instance, float dt)
        {
            if (__instance is not AutoHideRichTextWidget valueWidget)
                return;

            if (!IsDefectionValueWidget(valueWidget))
                return;

            // If the widget is still using the vanilla brush, swap to our dedicated brush which includes inline styles.
            if (valueWidget.Brush != null && string.Equals(valueWidget.Brush.Name, EncyclopediaValueBrushName, System.StringComparison.Ordinal))
            {
                UIContext? context = valueWidget.Context;
                if (context == null)
                    return;

                Brush clriBrush = context.GetBrush(ClriEncyclopediaValueBrushName);
                if (clriBrush != null && !ReferenceEquals(valueWidget.Brush, clriBrush))
                    valueWidget.Brush = clriBrush;
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch("OnHoverBegin")]
        private static void Postfix_OnHoverBegin(Widget __instance)
        {
            if (__instance is not AutoHideRichTextWidget valueWidget)
                return;

            if (!IsDefectionValueWidget(valueWidget))
                return;

            var hero = LastEncyclopediaClanLeader;
            if (hero == null)
                return;

            var tooltip = hero.HasMet
                ? DefectionPersuasionStrengthCalculator.GetDefectionChanceTooltip(hero)
                : new TextObject(LastUnknownHintText);
            if (tooltip == null)
                return;

            MBInformationManager.ShowHint(tooltip.ToString());
        }

        [HarmonyPostfix]
        [HarmonyPatch("OnHoverEnd")]
        private static void Postfix_OnHoverEnd(Widget __instance)
        {
            if (__instance is not AutoHideRichTextWidget valueWidget)
                return;

            if (!IsDefectionValueWidget(valueWidget))
                return;

            MBInformationManager.HideInformations();
        }

        private static bool IsDefectionValueWidget(AutoHideRichTextWidget valueWidget)
        {
            var text = valueWidget.Text;
            bool hasClriStyle = !string.IsNullOrEmpty(text) && text.Contains(ClriStyleMarker);

            if (hasClriStyle)
                return true;

            // Also allow "???" rows that belong to the Defection chance stat:
            if (valueWidget.ParentWidget is not { } parent)
                return false;

            if (parent.ChildCount != 2)
                return false;

            var definitionWidget = parent.GetChild(0) as AutoHideRichTextWidget;
            var defText = definitionWidget?.Text;
            if (string.IsNullOrEmpty(defText))
                return false;
            var defTextValue = defText!;

            var defectionDefinition = new TextObject(DefectionDefinitionSubstring).ToString();
            return !string.IsNullOrEmpty(defectionDefinition) && defTextValue.Contains(defectionDefinition);
        }
    }
#pragma warning restore BHA0001
}
