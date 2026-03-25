using CLRI.Helpers;
using HarmonyLib;
using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Pages;
using TaleWorlds.Core.ViewModelCollection.Generic;
using TaleWorlds.Core.ViewModelCollection.Information;
using TaleWorlds.Localization;

namespace CLRI.Patches.Encyclopedia
{
    [HarmonyPatch(typeof(EncyclopediaClanPageVM), nameof(EncyclopediaClanPageVM.Refresh))]
    internal static class EncyclopediaClanPageVMPatch
    {
        private const string DefectionChanceLabel = "{=CLRIDcLb01}Defection chance";

        private static void Postfix(EncyclopediaClanPageVM __instance)
        {
            var leader = __instance.Leader?.Hero;
            if (leader == null)
                return;

            if (leader == leader.MapFaction.Leader)
                return;

            EncyclopediaDefectionUiPatch.LastEncyclopediaClanLeader = leader;

            var overall = leader.HasMet ? DefectionPersuasionStrengthCalculator.GetOverallDefectionChanceText(leader) : new TextObject("???");
            if (overall == null)
                return;

            // ClanInfo uses the "LEFT:" convention.
            __instance.ClanInfo.Add(new StringPairItemVM($"{new TextObject(DefectionChanceLabel)}:", overall.ToString(), null));
            EncyclopediaDefectionUiPatch.LastUpdator = typeof(EncyclopediaClanPageVMPatch);
        }
    }
}
