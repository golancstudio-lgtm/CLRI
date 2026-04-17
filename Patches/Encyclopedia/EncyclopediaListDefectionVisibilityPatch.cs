using CLRI.Helpers;
using HarmonyLib;
using TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.List;
using TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Pages;

namespace CLRI.Patches.Encyclopedia
{
    /// <summary>
    /// After vanilla sets <see cref="EncyclopediaListItemVM.IsFiltered"/> from sidebar filters, layer CLRI hiding for
    /// "not relevant" rows only when the active sort is the CLRI defection comparer.
    /// </summary>
    [HarmonyPatch(typeof(EncyclopediaListVM), "UpdateFilters")]
    internal static class EncyclopediaListVmDefectionVisibilityPatch
    {
        private static void Postfix(EncyclopediaListVM __instance)
        {
            try
            {
                EncyclopediaDefectionListVisibility.Apply(__instance);
            }
            catch
            {
                // ignore
            }
        }
    }

    [HarmonyPatch(typeof(EncyclopediaListSortControllerVM), "OnSortSelectionChanged")]
    internal static class EncyclopediaListSortDefectionVisibilityPatch
    {
        private static void Postfix(EncyclopediaListSortControllerVM __instance)
        {
            try
            {
                EncyclopediaDefectionListVisibility.ApplyFromSortController(__instance);
            }
            catch
            {
                // ignore
            }
        }
    }
}
