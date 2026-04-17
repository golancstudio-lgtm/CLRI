using CLRI.Helpers;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Encyclopedia;
using TaleWorlds.CampaignSystem.Encyclopedia.Pages;
using TaleWorlds.Library;

namespace CLRI.Encyclopedia.Overrides
{
    [OverrideEncyclopediaModel(new[] { typeof(Clan) })]
    public sealed class ClriEncyclopediaClanPage : DefaultEncyclopediaClanPage
    {
        public ClriEncyclopediaClanPage()
            : base()
        {
            Debug.Print("CLRI: using ClriEncyclopediaClanPage override.", 0, Debug.DebugColor.White);
        }

        protected override IEnumerable<EncyclopediaSortController> InitializeSortControllers()
        {
            return base.InitializeSortControllers().Concat(new[]
            {
                new EncyclopediaSortController(
                    EncyclopediaDefectionDisplayHelper.DefectionLabel,
                    new EncyclopediaListClanDefectionComparer())
            });
        }

        private sealed class EncyclopediaListClanDefectionComparer : EncyclopediaListItemComparerBase
        {
            private static int GetSortTier(Clan c)
            {
                if (EncyclopediaDefectionDisplayHelper.IsClanRulingClanForList(c))
                    return 2;
                if (!EncyclopediaDefectionDisplayHelper.TryGetClanLeaderTarget(c, out var leader) || leader == null)
                    return 1;
                if (!leader.HasMet)
                    return 1;
                return 0;
            }

            public override int Compare(EncyclopediaListItem x, EncyclopediaListItem y)
            {
                var c1 = x.Object as Clan;
                var c2 = y.Object as Clan;
                if (c1 == null || c2 == null)
                    return 0;

                int t1 = GetSortTier(c1);
                int t2 = GetSortTier(c2);
                if (t1 != t2)
                    return t1.CompareTo(t2);

                if (t1 != 0)
                    return ResolveEquality(x, y);

                EncyclopediaDefectionDisplayHelper.TryGetClanLeaderTarget(c1, out var l1);
                EncyclopediaDefectionDisplayHelper.TryGetClanLeaderTarget(c2, out var l2);
                DefectionPersuasionStrengthCalculator.TryGetOverallDefectionStrength(l1!, out var s1);
                DefectionPersuasionStrengthCalculator.TryGetOverallDefectionStrength(l2!, out var s2);
                int score = s1.CompareTo(s2) * (IsAscending ? 1 : -1);
                return score == 0 ? ResolveEquality(x, y) : score;
            }

            public override string GetComparedValueText(EncyclopediaListItem item)
            {
                var clan = item.Object as Clan;
                if (clan == null)
                    return _emptyValue.ToString();

                if (EncyclopediaDefectionDisplayHelper.IsClanRulingClanForList(clan))
                    return EncyclopediaDefectionDisplayHelper.NotRelevantListValue.ToString();

                if (!EncyclopediaDefectionDisplayHelper.TryGetClanLeaderTarget(clan, out var leader) || leader == null)
                    return _emptyValue.ToString();

                if (!leader.HasMet)
                    return _missingValue.ToString();

                var text = DefectionPersuasionStrengthCalculator.GetOverallDefectionChanceText(leader, formatWithRichText: false);
                return text?.ToString() ?? _emptyValue.ToString();
            }
        }
    }
}
