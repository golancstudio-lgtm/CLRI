using CLRI.Helpers;
using CLRI.Patches.Encyclopedia;
using Bannerlord.UIExtenderEx.Attributes;
using Bannerlord.UIExtenderEx.ViewModels;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Pages;
using TaleWorlds.Core.ViewModelCollection.Generic;
using TaleWorlds.Localization;

namespace CLRI.Encyclopedia.Overrides
{
    [ViewModelMixin("RefreshValues")]
    public sealed class ClriEncyclopediaClanPageVMMixin : BaseViewModelMixin<EncyclopediaClanPageVM>
    {
        private bool loaded = false;
        public ClriEncyclopediaClanPageVMMixin(EncyclopediaClanPageVM vm)
            : base(vm)
        {
            loaded = false;
        }

        public override void OnRefresh()
        {
            if (loaded)
                return;
            var vm = ViewModel;
            if (vm == null)
                return;

            if (!EncyclopediaDefectionDisplayHelper.TryGetClanLeaderTarget(vm.Leader?.Hero?.Clan, out var leader) || leader == null)
                return;

            var overall = leader.HasMet
                ? DefectionPersuasionStrengthCalculator.GetOverallDefectionChanceText(leader)
                : new TextObject("???");
            if (overall == null)
                return;

            vm.ClanInfo.Add(new StringPairItemVM(
                $"{EncyclopediaDefectionDisplayHelper.DefectionChanceLabel}:",
                overall.ToString(),
                null));

            EncyclopediaDefectionUiPatch.LastEncyclopediaClanLeader = leader;
            EncyclopediaDefectionUiPatch.LastUnknownHintText =
                EncyclopediaDefectionDisplayHelper.GetUnknownHintTextForTarget(isHeroPage: false);
            loaded = true;
        }
    }
}
