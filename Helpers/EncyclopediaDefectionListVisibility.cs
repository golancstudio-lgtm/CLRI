using System;
using System.Reflection;
using CLRI.Encyclopedia.Overrides;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Encyclopedia;
using TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.List;
using TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Pages;
using TaleWorlds.Library;

namespace CLRI.Helpers
{
    /// <summary>
    /// Hides "not relevant" encyclopedia rows only while the CLRI defection sort is selected (see <see cref="EncyclopediaListSortControllerVM.OnSortSelectionChanged"/>).
    /// Sidebar filters still use <see cref="EncyclopediaPage.IsFiltered"/>; we OR in defection hiding on top.
    /// </summary>
    internal static class EncyclopediaDefectionListVisibility
    {
        private static readonly Type? HeroDefectionComparerType =
            typeof(ClriEncyclopediaHeroPage).GetNestedType("EncyclopediaListHeroDefectionComparer", BindingFlags.NonPublic);

        private static readonly Type? ClanDefectionComparerType =
            typeof(ClriEncyclopediaClanPage).GetNestedType("EncyclopediaListClanDefectionComparer", BindingFlags.NonPublic);

        internal static bool IsClriDefectionComparer(EncyclopediaListItemComparerBase? comparer)
        {
            if (comparer == null)
                return false;
            var t = comparer.GetType();
            return t == HeroDefectionComparerType || t == ClanDefectionComparerType;
        }

        internal static bool ShouldHideRowForDefectionSort(EncyclopediaPage page, object? rowObject)
        {
            if (rowObject == null)
                return false;
            if (page.HasIdentifierType(typeof(Hero)) && rowObject is Hero hero)
                return EncyclopediaDefectionDisplayHelper.IsHeroDefectionNotRelevantForList(hero);
            if (page.HasIdentifierType(typeof(Clan)) && rowObject is Clan clan)
                return EncyclopediaDefectionDisplayHelper.IsClanRulingClanForList(clan);
            return false;
        }

        /// <summary>
        /// Recomputes <see cref="EncyclopediaListItemVM.IsFiltered"/> as vanilla filter OR defection-only hiding.
        /// </summary>
        internal static void Apply(EncyclopediaListVM listVm)
        {
            if (listVm?.Items == null || listVm.Page == null || listVm.SortController == null)
                return;

            var comparer = listVm.SortController.SortSelection?.SelectedItem?.Comparer?.SortController?.Comparer;
            bool defectionSortActive = IsClriDefectionComparer(comparer);

            foreach (var item in listVm.Items)
            {
                bool baseFiltered = listVm.Page.IsFiltered(item.Object);
                bool defectionFiltered = defectionSortActive && ShouldHideRowForDefectionSort(listVm.Page, item.Object);
                item.IsFiltered = baseFiltered || defectionFiltered;
                if (defectionSortActive)
                {
                    item.PlayerCanSeeValues = item.ComparedValue != "???";
                }
            }
        }

        /// <summary>
        /// Same as <see cref="Apply"/> but when only <see cref="EncyclopediaListSortControllerVM"/> and its private fields are available.
        /// </summary>
        internal static void ApplyFromSortController(EncyclopediaListSortControllerVM sortVm)
        {
            if (sortVm == null)
                return;

            var itemsField = typeof(EncyclopediaListSortControllerVM).GetField("_items", BindingFlags.NonPublic | BindingFlags.Instance);
            var pageField = typeof(EncyclopediaListSortControllerVM).GetField("_page", BindingFlags.NonPublic | BindingFlags.Instance);
            var items = itemsField?.GetValue(sortVm) as MBBindingList<EncyclopediaListItemVM>;
            var page = pageField?.GetValue(sortVm) as EncyclopediaPage;
            if (items == null || page == null)
                return;

            var comparer = sortVm.SortSelection?.SelectedItem?.Comparer?.SortController?.Comparer;
            bool defectionSortActive = IsClriDefectionComparer(comparer);

            foreach (var item in items)
            {
                bool baseFiltered = page.IsFiltered(item.Object);
                bool defectionFiltered = defectionSortActive && ShouldHideRowForDefectionSort(page, item.Object);
                item.IsFiltered = baseFiltered || defectionFiltered;
                if (defectionSortActive)
                {
                    item.PlayerCanSeeValues = item.ComparedValue != "???";
                }
            }
        }
    }
}
