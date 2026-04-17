using CLRI.Helpers;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Encyclopedia;
using TaleWorlds.CampaignSystem.Encyclopedia.Pages;
using TaleWorlds.Library;

namespace CLRI.Encyclopedia.Overrides
{
    [OverrideEncyclopediaModel(new[] { typeof(Hero) })]
    public sealed class ClriEncyclopediaHeroPage : DefaultEncyclopediaHeroPage
    {
        public ClriEncyclopediaHeroPage()
            : base()
        {
            Debug.Print("CLRI: using ClriEncyclopediaHeroPage override.", 0, Debug.DebugColor.White);
        }

        protected override IEnumerable<EncyclopediaSortController> InitializeSortControllers()
        {
            return base.InitializeSortControllers().Concat(new[]
            {
                new EncyclopediaSortController(
                    EncyclopediaDefectionDisplayHelper.DefectionLabel,
                    new EncyclopediaListHeroDefectionComparer())
            });
        }

        private sealed class EncyclopediaListHeroDefectionComparer : EncyclopediaListItemComparerBase
        {
            private static int GetSortTier(Hero h)
            {
                if (EncyclopediaDefectionDisplayHelper.IsHeroDefectionNotRelevantForList(h))
                    return 3;
                if (!h.HasMet)
                    return 2;
                return 0;
            }

            public override int Compare(EncyclopediaListItem x, EncyclopediaListItem y)
            {
                var h1 = x.Object as Hero;
                var h2 = y.Object as Hero;
                if (h1 == null || h2 == null)
                    return 0;

                int t1 = GetSortTier(h1);
                int t2 = GetSortTier(h2);
                if (t1 != t2)
                    return t1.CompareTo(t2);

                if (t1 != 0)
                    return ResolveEquality(x, y);

                DefectionPersuasionStrengthCalculator.TryGetOverallDefectionStrength(h1, out var s1);
                DefectionPersuasionStrengthCalculator.TryGetOverallDefectionStrength(h2, out var s2);
                int score = s1.CompareTo(s2) * (IsAscending ? 1 : -1);
                return score == 0 ? ResolveEquality(x, y) : score;
            }

            public override string GetComparedValueText(EncyclopediaListItem item)
            {
                var hero = item.Object as Hero;
                if (hero == null)
                    return _emptyValue.ToString();

                if (EncyclopediaDefectionDisplayHelper.IsHeroDefectionNotRelevantForList(hero))
                    return EncyclopediaDefectionDisplayHelper.NotRelevantListValue.ToString();

                if (!hero.HasMet)
                    return _missingValue.ToString();

                var text = DefectionPersuasionStrengthCalculator.GetOverallDefectionChanceText(hero, formatWithRichText: false);
                return text?.ToString() ?? _emptyValue.ToString();
            }
        }
    }
}
