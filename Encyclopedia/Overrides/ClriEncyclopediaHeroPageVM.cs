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
    public sealed class ClriEncyclopediaHeroPageVMMixin : BaseViewModelMixin<EncyclopediaHeroPageVM>
    {
        private bool loaded = false;
        public ClriEncyclopediaHeroPageVMMixin(EncyclopediaHeroPageVM vm)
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

            var hero = vm.Obj as Hero;
            if (hero == null)
                return;
            if (hero.Clan?.Leader != hero || hero.MapFaction?.Leader == hero)
                return;

            var overall = hero.HasMet
                ? DefectionPersuasionStrengthCalculator.GetOverallDefectionChanceText(hero)
                : new TextObject("???");
            if (overall == null)
                return;

            vm.Stats.Add(new StringPairItemVM(
                $"{EncyclopediaDefectionDisplayHelper.DefectionChanceLabel}:",
                overall.ToString(),
                null));

            EncyclopediaDefectionUiPatch.LastEncyclopediaClanLeader = hero;
            EncyclopediaDefectionUiPatch.LastUnknownHintText =
                EncyclopediaDefectionDisplayHelper.GetUnknownHintTextForTarget(isHeroPage: true);
            loaded = true;
        }
    }
}
