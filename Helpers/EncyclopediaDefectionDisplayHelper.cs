using TaleWorlds.CampaignSystem;
using TaleWorlds.Localization;

namespace CLRI.Helpers
{
    internal static class EncyclopediaDefectionDisplayHelper
    {
        internal static readonly TextObject DefectionChanceLabel = new TextObject("{=CLRIDcLb01}Defection chance");
        internal static readonly TextObject DefectionLabel = new TextObject("{=CLRINqrW8e}Defection");
        internal static readonly TextObject NotRelevantListValue = new TextObject("{=CLRIcCPsIZ}Not Relevant");

        /// <summary>
        /// Kingdom ruler (map faction leader) or wanderer: defection column is not meaningful for encyclopedia list.
        /// </summary>
        internal static bool IsHeroDefectionNotRelevantForList(Hero? hero)
        {
            if (hero == null)
                return false;
            if (hero.IsWanderer)
                return true;
            return hero.MapFaction?.Leader == hero || hero.Clan?.Leader != hero;
        }

        /// <summary>
        /// Clan whose leader rules their kingdom (ruling clan): same as when <see cref="TryGetClanLeaderTarget"/> is false for that reason.
        /// </summary>
        internal static bool IsClanRulingClanForList(Clan? clan)
        {
            var leader = clan?.Leader;
            if (leader == null)
                return false;
            return leader.MapFaction?.Leader == leader;
        }

        internal static bool TryGetClanLeaderTarget(Clan? clan, out Hero? leader)
        {
            leader = clan?.Leader;
            if (leader?.MapFaction?.Leader == leader)
                return false;
            return leader != null;
        }

        internal static string GetUnknownHintTextForTarget(bool isHeroPage)
        {
            return new TextObject(isHeroPage
                ? "{=CLRIYmMh01}You must meet hero first."
                : "{=CLRIYmMc01}You must meet clan leader first.").ToString();
        }
    }
}
