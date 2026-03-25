using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Pages;
using TaleWorlds.Core.ViewModelCollection.Generic;
using TaleWorlds.Core.ViewModelCollection.Information;
using CLRI.Helpers;
using System;
using TaleWorlds.Localization;

namespace CLRI.Patches.Encyclopedia
{
    [HarmonyPatch(typeof(EncyclopediaHeroPageVM), "RefreshValues")]
    internal static class EncyclopediaHeroPageVMPatch
    {
        private const string DefectionChanceLabel = "{=CLRIDcLb01}Defection chance";

        private static void Postfix(EncyclopediaHeroPageVM __instance)
        {
            var hero = AccessTools.FieldRefAccess<EncyclopediaHeroPageVM, Hero>(__instance, "_hero");
            if (hero?.Clan == null || hero != hero.Clan.Leader)
                return;

            if (hero == hero.MapFaction.Leader)
                return;

            EncyclopediaDefectionUiPatch.LastEncyclopediaClanLeader = hero;

            var overall = hero.HasMet ? DefectionPersuasionStrengthCalculator.GetOverallDefectionChanceText(hero) : new TextObject("???");
            if (overall == null)
                return;

            // Hero page stats list does not include ':' in the definition text.
            __instance.Stats.Add(new StringPairItemVM(new TextObject($"{DefectionChanceLabel}:").ToString(), overall.ToString(), null));
            EncyclopediaDefectionUiPatch.LastUpdator = typeof(EncyclopediaHeroPageVMPatch);
        }
    }
}
