using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Conversation.Persuasion;
using TaleWorlds.CampaignSystem.LogEntries;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using MathF = TaleWorlds.Library.MathF;

namespace CLRI.Helpers
{
    /// <summary>
    /// Persuasion chance calculation aligned with TaleWorlds.CampaignSystem:
    /// <see cref="TaleWorlds.CampaignSystem.ComponentInterfaces.PersuasionModel"/> and
    /// <see cref="TaleWorlds.CampaignSystem.GameComponents.DefaultPersuasionModel"/>.
    ///
    /// GetChances(optionArgs, ..., difficultyMultiplier) logic (DefaultPersuasionModel):
    /// 1. defaultSuccessChance = GetDefaultSuccessChance(optionArgs, difficultyMultiplier):
    ///    - skillValue = MainHero.GetSkillValue(optionArgs.SkillUsed)
    ///    - traitContrib = (TraitEffect.Positive ? MainHero.GetTraitLevel(optionArgs.TraitUsed) : -GetTraitLevel(TraitUsed)); clamped to [-1, 2]
    ///    - num2: if traitContrib &lt;= 0 → 0.2 + (traitContrib - (-1)) * 0.4; else if &lt;= 1 → 0.6 + traitContrib * 0.6; else → 1.2 + (traitContrib - 1) * 0.4
    ///    - result = Clamp((100 - difficultyMultiplier / (0.01 * (100 + skillValue * num2))) / 100, 0.1, 1)
    /// 2. Argument strength multipliers (successChance, critFailChance): ExtremelyHard 0.05/0.15, VeryHard 0.15/0.2, Hard 0.35/0.15, Normal 0.55/0.15, Easy 0.7/0, VeryEasy 0.8/0, ExtremelyEasy 0.9/0
    /// 3. bonusSuccessChance = GetBonusSuccessChance(optionArgs): skill cap (Charm/MaxSkillRequiredForEpicPerkBonus * 0.2, max 0.2), ImposingStature perk, DifficultyModel.GetPersuasionBonusChance()
    /// 4. successChance = Clamp(successChance * bonusSuccessChance, 0, 1); critFailChance = Clamp(critFailChance * (2 - bonusSuccessChance), 0, 1)
    /// 5. If optionArgs.GivesCriticalSuccess: critSuccessChance = successChance, successChance = 0; MeaningfulFavors can add to critSuccessChance
    /// 6. failChance = 1 - critSuccessChance - successChance - critFailChance
    ///
    /// GetDifficulty(PersuasionDifficulty): VeryEasy 0.9, Easy 0.8, EasyMedium 0.7, Medium 0.6, MediumHard 0.5, Hard 0.4, VeryHard 0.3, UltraHard 0.2, Impossible 0.1.
    /// GetArgumentStrengthBasedOnTargetTraits(character, traitCorrelations): sums (character + Player) trait levels * correlation; compares to ±(sum |correlation|)/6 for VeryEasy/VeryHard, else ExtremelyEasy/Hard/Normal.
    /// </summary>
    public static class DefectionPersuasionStrengthCalculator
    {
        /// <summary>
        /// Builds a tooltip text describing the defection persuasion chances for the given lord (e.g. OneToOneConversationHero).
        /// Uses Trust, Oath, Loyalty and Self-interest strengths from this calculator. Returns null if lord or context is invalid.
        /// When <paramref name="formatWithRichText"/> is false, strength labels are plain text (no Gauntlet RichText tags).
        /// </summary>
        public static TextObject? GetDefectionChanceTooltip(Hero lord, bool formatWithRichText = true)
        {
            if (lord?.Clan == null || Hero.MainHero?.Clan == null)
                return null;

            var player = Hero.MainHero;
            var lordClan = lord.Clan;
            var playerClan = player.Clan;
            var lordKingdom = lordClan.Kingdom;
            var playerKingdom = playerClan.Kingdom;

            if (lordKingdom == null || playerKingdom == null || lordKingdom == playerKingdom)
                return null;

            var currentLiege = lordKingdom.Leader;
            var newLiege = playerKingdom.Leader ?? player;
            if (currentLiege == null)
                return null;

            (bool hasPoliticsAbuseOfPowerLog, bool hasPoliticsShowedWeaknessLog, bool hasPoliticsSlightedClanLog) = GetPoliticsLogFlags(lord, currentLiege);

            int relationWithPlayer = CharacterRelationManager.GetHeroRelation(lord, player);
            var trustStrength = GetTrustOpeningStrength(relationWithPlayer);

            // Match LordDefectionCampaignBehavior: Hero.IsEnemy uses relation < DiplomacyModel.MinNeutralRelationLimit (default -25)
            bool lordIsEnemyOfCurrentLiege = IsEnemy(lord, currentLiege);
            int lordHonor = lord.GetTraitLevel(DefaultTraits.Honor);
            int lordMercy = lord.GetTraitLevel(DefaultTraits.Mercy);
            int lordEgalitarian = lord.GetTraitLevel(DefaultTraits.Egalitarian);
            int lordOligarchic = lord.GetTraitLevel(DefaultTraits.Oligarchic);
            int lordAuthoritarian = lord.GetTraitLevel(DefaultTraits.Authoritarian);
            int currentLiegeEgalitarian = currentLiege.GetTraitLevel(DefaultTraits.Egalitarian);
            int currentLiegeOligarchic = currentLiege.GetTraitLevel(DefaultTraits.Oligarchic);
            int currentLiegeAuthoritarian = currentLiege.GetTraitLevel(DefaultTraits.Authoritarian);
            int currentLiegeMercy = currentLiege.GetTraitLevel(DefaultTraits.Mercy);
            int currentLiegeHonor = currentLiege.GetTraitLevel(DefaultTraits.Honor);
            int newLiegeEgalitarian = newLiege.GetTraitLevel(DefaultTraits.Egalitarian);
            int newLiegeOligarchic = newLiege.GetTraitLevel(DefaultTraits.Oligarchic);
            int newLiegeAuthoritarian = newLiege.GetTraitLevel(DefaultTraits.Authoritarian);
            int newLiegeMercy = newLiege.GetTraitLevel(DefaultTraits.Mercy);

            var oathStrength = GetOathStrength(
                lordIsEnemyOfCurrentLiege,
                hasPoliticsAbuseOfPowerLog,
                lordHonor, lordMercy,
                hasPoliticsShowedWeaknessLog,
                newLiegeMercy,
                lordEgalitarian, lordOligarchic,
                newLiegeEgalitarian, newLiegeOligarchic, newLiegeAuthoritarian);

            bool lordIsEnemyOfNewLiege = IsEnemy(lord, newLiege);
            bool lordIsFriendOfCurrentLiege = CharacterRelationManager.GetHeroRelation(lord, currentLiege) >= 20;

            var loyaltyStrength = GetLoyaltyStrength(
                hasPoliticsSlightedClanLog,
                lordIsEnemyOfNewLiege,
                lordIsFriendOfCurrentLiege,
                lordEgalitarian, currentLiegeEgalitarian,
                lordOligarchic, currentLiegeOligarchic,
                lordAuthoritarian, currentLiegeAuthoritarian,
                lordMercy, currentLiegeMercy,
                lordHonor, currentLiegeHonor);

            int currentLiegeFactionSettlementCount = lordKingdom.Settlements?.Count ?? 0;
            int newLiegeFactionSettlementCount = playerKingdom.Settlements?.Count ?? 0;
            float newLiegeClanRenown = playerClan.Renown;
            bool newLiegeIsPlayer = newLiege == player;

            var selfInterestStrength = GetSelfInterestStrength(
                newLiegeClanRenown,
                newLiegeIsPlayer,
                newLiegeFactionSettlementCount,
                currentLiegeFactionSettlementCount);

            var overallStrength = GetOverallStrength(trustStrength, oathStrength, loyaltyStrength, selfInterestStrength);

            string Fmt(PersuasionArgumentStrength s) =>
                formatWithRichText ? FormatStrengthWithRichText(s) : FormatStrength(s);

            string overallStr = Fmt(overallStrength);
            string trustStr = Fmt(trustStrength);
            string oathStr = Fmt(oathStrength);
            string loyaltyStr = Fmt(loyaltyStrength);
            string selfStr = Fmt(selfInterestStrength);

            // Persuasion model chances (success %) for each task using representative Charm+Honor option.
            string trustPct = FormatChanceFromModel(trustStrength);
            string oathPct = FormatChanceFromModel(oathStrength);
            string loyaltyPct = FormatChanceFromModel(loyaltyStrength);
            string selfPct = FormatChanceFromModel(selfInterestStrength);

            return new TextObject(
                "{=CLRIDcTp01}Defection chance: {OVERALL}\nTrust: {TRUST} {TRUST_PCT}\nOath: {OATH} {OATH_PCT}\nLoyalty: {LOYALTY} {LOYALTY_PCT}\nSelf-interest: {SELF} {SELF_PCT}",
                new Dictionary<string, object>
                {
                    ["OVERALL"] = overallStr,
                    ["TRUST"] = trustStr,
                    ["TRUST_PCT"] = trustPct,
                    ["OATH"] = oathStr,
                    ["OATH_PCT"] = oathPct,
                    ["LOYALTY"] = loyaltyStr,
                    ["LOYALTY_PCT"] = loyaltyPct,
                    ["SELF"] = selfStr,
                    ["SELF_PCT"] = selfPct
                });
        }

        /// <summary>
        /// Returns a TextObject for the overall defection chance line only (e.g. "Hard").
        /// Use when joining with the original player line text. Returns null if context is invalid.
        /// When <paramref name="formatWithRichText"/> is false, the label is plain text (no RichText tags).
        /// </summary>
        public static TextObject? GetOverallDefectionChanceText(Hero lord, bool formatWithRichText = true)
        {
            if (!TryGetOverallDefectionStrength(lord, out var overallStrength))
                return null;
            string overallStr = formatWithRichText ? FormatStrengthWithRichText(overallStrength) : FormatStrength(overallStrength);
            return new TextObject("{OVERALL}", new Dictionary<string, object> { ["OVERALL"] = overallStr });
        }

        public static bool TryGetOverallDefectionStrength(Hero lord, out PersuasionArgumentStrength overallStrength)
        {
            overallStrength = PersuasionArgumentStrength.Normal;
            if (lord?.Clan == null || Hero.MainHero?.Clan == null)
                return false;

            var player = Hero.MainHero;
            var lordClan = lord.Clan;
            var playerClan = player.Clan;
            var lordKingdom = lordClan.Kingdom;
            var playerKingdom = playerClan.Kingdom;

            if (lordKingdom == null || playerKingdom == null || lordKingdom == playerKingdom)
                return false;

            var currentLiege = lordKingdom.Leader;
            var newLiege = playerKingdom.Leader ?? player;
            if (currentLiege == null)
                return false;

            (bool hasPoliticsAbuseOfPowerLog, bool hasPoliticsShowedWeaknessLog, bool hasPoliticsSlightedClanLog) = GetPoliticsLogFlags(lord, currentLiege);

            int relationWithPlayer = CharacterRelationManager.GetHeroRelation(lord, player);
            var trustStrength = GetTrustOpeningStrength(relationWithPlayer);
            bool lordIsEnemyOfCurrentLiege = IsEnemy(lord, currentLiege);
            int lordHonor = lord.GetTraitLevel(DefaultTraits.Honor);
            int lordMercy = lord.GetTraitLevel(DefaultTraits.Mercy);
            int lordEgalitarian = lord.GetTraitLevel(DefaultTraits.Egalitarian);
            int lordOligarchic = lord.GetTraitLevel(DefaultTraits.Oligarchic);
            int lordAuthoritarian = lord.GetTraitLevel(DefaultTraits.Authoritarian);
            int currentLiegeEgalitarian = currentLiege.GetTraitLevel(DefaultTraits.Egalitarian);
            int currentLiegeOligarchic = currentLiege.GetTraitLevel(DefaultTraits.Oligarchic);
            int currentLiegeAuthoritarian = currentLiege.GetTraitLevel(DefaultTraits.Authoritarian);
            int currentLiegeMercy = currentLiege.GetTraitLevel(DefaultTraits.Mercy);
            int currentLiegeHonor = currentLiege.GetTraitLevel(DefaultTraits.Honor);
            int newLiegeEgalitarian = newLiege.GetTraitLevel(DefaultTraits.Egalitarian);
            int newLiegeOligarchic = newLiege.GetTraitLevel(DefaultTraits.Oligarchic);
            int newLiegeAuthoritarian = newLiege.GetTraitLevel(DefaultTraits.Authoritarian);
            int newLiegeMercy = newLiege.GetTraitLevel(DefaultTraits.Mercy);

            var oathStrength = GetOathStrength(
                lordIsEnemyOfCurrentLiege, hasPoliticsAbuseOfPowerLog, lordHonor, lordMercy, hasPoliticsShowedWeaknessLog, newLiegeMercy,
                lordEgalitarian, lordOligarchic, newLiegeEgalitarian, newLiegeOligarchic, newLiegeAuthoritarian);

            bool lordIsEnemyOfNewLiege = IsEnemy(lord, newLiege);
            bool lordIsFriendOfCurrentLiege = CharacterRelationManager.GetHeroRelation(lord, currentLiege) >= 20;
            var loyaltyStrength = GetLoyaltyStrength(
                hasPoliticsSlightedClanLog, lordIsEnemyOfNewLiege, lordIsFriendOfCurrentLiege,
                lordEgalitarian, currentLiegeEgalitarian, lordOligarchic, currentLiegeOligarchic,
                lordAuthoritarian, currentLiegeAuthoritarian, lordMercy, currentLiegeMercy, lordHonor, currentLiegeHonor);

            int currentLiegeFactionSettlementCount = lordKingdom.Settlements?.Count ?? 0;
            int newLiegeFactionSettlementCount = playerKingdom.Settlements?.Count ?? 0;
            float newLiegeClanRenown = playerClan.Renown;
            bool newLiegeIsPlayer = newLiege == player;
            var selfInterestStrength = GetSelfInterestStrength(
                newLiegeClanRenown, newLiegeIsPlayer, newLiegeFactionSettlementCount, currentLiegeFactionSettlementCount);

            overallStrength = GetOverallStrength(trustStrength, oathStrength, loyaltyStrength, selfInterestStrength);
            return true;
        }

        /// <summary>
        /// Matches Hero.IsEnemy: true when relation between the two heroes is below DiplomacyModel.MinNeutralRelationLimit (default -25).
        /// Used for Oath (lord vs current liege) and Loyalty (lord vs new liege) strength in GetPersuasionTasksForDefection.
        /// </summary>
        private static bool IsEnemy(Hero a, Hero b)
        {
            if (a == null || b == null)
                return false;
            int limit = Campaign.Current?.Models?.DiplomacyModel?.MinNeutralRelationLimit ?? -25;
            return CharacterRelationManager.GetHeroRelation(a, b) < limit;
        }

        /// <summary>
        /// Checks campaign log entries for politics-related flags used in defection persuasion (oath and loyalty tasks).
        /// Mirrors LordDefectionCampaignBehavior.GetPersuasionTasksForDefection: iterates GameActionLogs and uses
        /// LogEntry.GetValueAsPoliticsAbuseOfPower, GetValueAsPoliticsShowedWeakness, GetValueAsPoliticsSlightedClan
        /// with (lord, currentLiege). Returns true for each flag if any log returns a value greater than zero.
        /// </summary>
        public static (bool hasPoliticsAbuseOfPowerLog, bool hasPoliticsShowedWeaknessLog, bool hasPoliticsSlightedClanLog) GetPoliticsLogFlags(Hero lord, Hero currentLiege)
        {
            bool hasAbuseOfPower = false;
            bool hasShowedWeakness = false;
            bool hasSlightedClan = false;

            var logHistory = Campaign.Current?.LogEntryHistory;
            if (logHistory?.GameActionLogs == null || lord == null || currentLiege == null)
                return (false, false, false);

            foreach (LogEntry log in logHistory.GameActionLogs)
            {
                if (log == null || !log.IsValid())
                    continue;
                if (!hasAbuseOfPower && log.GetValueAsPoliticsAbuseOfPower(lord, currentLiege) > 0)
                    hasAbuseOfPower = true;
                if (!hasShowedWeakness && log.GetValueAsPoliticsShowedWeakness(lord, currentLiege) > 0)
                    hasShowedWeakness = true;
                if (!hasSlightedClan && log.GetValueAsPoliticsSlightedClan(lord, currentLiege) > 0)
                    hasSlightedClan = true;
                if (hasAbuseOfPower && hasShowedWeakness && hasSlightedClan)
                    break;
            }

            return (hasAbuseOfPower, hasShowedWeakness, hasSlightedClan);
        }

        /// <summary>
        /// Gets the persuasion difficulty used by the game for success chance, based on the player's campaign option
        /// (CampaignOptions.PersuasionSuccessChance: VeryEasy → VeryEasy, Easy → Easy, Realistic → Medium).
        /// </summary>
        public static PersuasionDifficulty GetCurrentPersuasionDifficulty()
        {
            var option = CampaignOptions.PersuasionSuccessChance;
            return option switch
            {
                CampaignOptions.Difficulty.VeryEasy => PersuasionDifficulty.VeryEasy,
                CampaignOptions.Difficulty.Easy => PersuasionDifficulty.Easy,
                _ => PersuasionDifficulty.Medium // Realistic or null
            };
        }

        /// <summary>
        /// Gets the difficulty multiplier used by DefaultPersuasionModel.GetDifficulty (e.g. Medium → 0.6).
        /// Uses the game's PersuasionModel when available; otherwise returns the same mapping locally.
        /// </summary>
        public static float GetDifficultyMultiplier(PersuasionDifficulty difficulty)
        {
            var model = Campaign.Current?.Models.PersuasionModel;
            if (model != null)
                return model.GetDifficulty(difficulty);
            return difficulty switch
            {
                PersuasionDifficulty.VeryEasy => 0.9f,
                PersuasionDifficulty.Easy => 0.8f,
                PersuasionDifficulty.EasyMedium => 0.7f,
                PersuasionDifficulty.Medium => 0.6f,
                PersuasionDifficulty.MediumHard => 0.5f,
                PersuasionDifficulty.Hard => 0.4f,
                PersuasionDifficulty.VeryHard => 0.3f,
                PersuasionDifficulty.UltraHard => 0.2f,
                PersuasionDifficulty.Impossible => 0.1f,
                _ => 1f
            };
        }

        /// <summary>
        /// Calculates persuasion chances from the game's PersuasionModel using the given option args and difficulty.
        /// Uses: PersuasionOptionArgs (SkillUsed, TraitUsed, TraitEffect, ArgumentStrength, GivesCriticalSuccess),
        /// PersuasionDifficulty (via GetDifficulty → multiplier), and the model's GetDefaultSuccessChance (player skill + trait)
        /// and GetBonusSuccessChance (skill cap, ImposingStature, difficulty bonus). Default difficulty = current campaign option.
        /// </summary>
        /// <param name="optionArgs">Full option: skill, trait, trait effect, argument strength, gives critical success, etc.</param>
        /// <param name="difficulty">Persuasion difficulty; defaults to current campaign option.</param>
        /// <returns>(successChance, critSuccessChance, critFailChance, failChance) from PersuasionModel.GetChances.</returns>
        public static (float successChance, float critSuccessChance, float critFailChance, float failChance) GetChancesForOption(
            PersuasionOptionArgs optionArgs,
            PersuasionDifficulty? difficulty = null)
        {
            if (optionArgs == null)
                return (0f, 0f, 0f, 1f);

            var model = Campaign.Current?.Models.PersuasionModel;
            if (model == null)
                return (0f, 0f, 0f, 1f);

            PersuasionDifficulty effectiveDifficulty = difficulty ?? GetCurrentPersuasionDifficulty();
            float multiplier = model.GetDifficulty(effectiveDifficulty);
            model.GetChances(optionArgs, out float successChance, out float critSuccessChance, out float critFailChance, out float failChance, multiplier);
            return (successChance, critSuccessChance, critFailChance, failChance);
        }

        /// <summary>
        /// Gets argument strength from the game's PersuasionModel based on target character and trait correlations
        /// (DefaultPersuasionModel.GetArgumentStrengthBasedOnTargetTraits). Uses character and player trait levels
        /// weighted by correlation; compares sum to ±(sum of |correlation|)/6 for VeryEasy/VeryHard, else ExtremelyEasy/Hard/Normal.
        /// </summary>
        /// <param name="character">Target character (e.g. one-to-one conversation hero).</param>
        /// <param name="traitCorrelations">Pairs of (TraitObject, correlation weight).</param>
        /// <returns>PersuasionArgumentStrength from the model, or Normal if model/correlation missing.</returns>
        public static PersuasionArgumentStrength GetArgumentStrengthBasedOnTargetTraits(
            CharacterObject character,
            Tuple<TraitObject, int>[] traitCorrelations)
        {
            if (character == null || traitCorrelations == null || traitCorrelations.Length == 0)
                return PersuasionArgumentStrength.Normal;

            var model = Campaign.Current?.Models.PersuasionModel;
            if (model == null)
                return PersuasionArgumentStrength.Normal;

            return model.GetArgumentStrengthBasedOnTargetTraits(character, traitCorrelations);
        }

        /// <summary>
        /// Convenience: builds a PersuasionOptionArgs (Charm, Honor, Positive, no crit) and returns chances via the model.
        /// By default uses the current campaign persuasion difficulty. For full control use GetChancesForOption(optionArgs, difficulty).
        /// </summary>
        /// <param name="strength">The PersuasionArgumentStrength (e.g. from GetTrustOpeningStrength, GetOathStrength, or GetArgumentStrengthBasedOnTargetTraits).</param>
        /// <param name="difficulty">Persuasion difficulty; defaults to current campaign option.</param>
        /// <returns>(successChance, critSuccessChance, critFailChance, failChance) from PersuasionModel.GetChances.</returns>
        public static (float successChance, float critSuccessChance, float critFailChance, float failChance) GetChancesForArgumentStrength(
            PersuasionArgumentStrength strength,
            PersuasionDifficulty? difficulty = null)
        {
            var optionArgs = new PersuasionOptionArgs(
                DefaultSkills.Charm,
                DefaultTraits.Honor,
                TraitEffect.Positive,
                strength,
                givesCriticalSuccess: false,
                TextObject.GetEmpty(),
                null,
                false,
                false,
                false);
            return GetChancesForOption(optionArgs, difficulty);
        }

        /// <summary>
        /// CLRI RichText style names (defined in `CLRI.Brushes.xml`) used for consistent coloring across
        /// conversation option text and hint tooltips.
        /// </summary>
        private const string DefectionStyleExtremelyEasy = "CLRI.Defection.ExtremelyEasy";
        private const string DefectionStyleVeryEasy = "CLRI.Defection.VeryEasy";
        private const string DefectionStyleEasy = "CLRI.Defection.Easy";
        private const string DefectionStyleNormal = "CLRI.Defection.Normal";
        private const string DefectionStyleHard = "CLRI.Defection.Hard";
        private const string DefectionStyleVeryHard = "CLRI.Defection.VeryHard";
        private const string DefectionStyleExtremelyHard = "CLRI.Defection.ExtremelyHard";

        /// <summary>
        /// Returns strength text wrapped in Gauntlet RichText markup for the conversation option widget
        /// (Positive = green, Neutral = gray, Negative = red). Same format as PersuasionOptionVM.GetPersuasionAdditionalText.
        /// </summary>
        private static string FormatStrengthWithRichText(PersuasionArgumentStrength s)
        {
            string style = s switch
            {
                PersuasionArgumentStrength.ExtremelyEasy => DefectionStyleExtremelyEasy,
                PersuasionArgumentStrength.VeryEasy => DefectionStyleVeryEasy,
                PersuasionArgumentStrength.Easy => DefectionStyleEasy,
                PersuasionArgumentStrength.Normal => DefectionStyleNormal,
                PersuasionArgumentStrength.Hard => DefectionStyleHard,
                PersuasionArgumentStrength.VeryHard => DefectionStyleVeryHard,
                PersuasionArgumentStrength.ExtremelyHard => DefectionStyleExtremelyHard,
                _ => DefectionStyleNormal
            };
            string text = FormatStrength(s);
            return $"<a style=\"{style}\"><b>{text}</b></a>";
        }

        /// <summary>
        /// Returns strength as plain text. The game's hint UI does not render RichText/color,
        /// so we only use plain labels here.
        /// </summary>
        private static string FormatStrength(PersuasionArgumentStrength s)
        {
            return s switch
            {
                PersuasionArgumentStrength.ExtremelyHard => new TextObject("{=CLRIExHr01}Extremely hard").ToString(),
                PersuasionArgumentStrength.VeryHard => new TextObject("{=CLRIVyHr01}Very hard").ToString(),
                PersuasionArgumentStrength.Hard => new TextObject("{=CLRIHrd001}Hard").ToString(),
                PersuasionArgumentStrength.Normal => new TextObject("{=CLRINrm001}Normal").ToString(),
                PersuasionArgumentStrength.Easy => new TextObject("{=CLRIEsy001}Easy").ToString(),
                PersuasionArgumentStrength.VeryEasy => new TextObject("{=CLRIVyEs01}Very easy").ToString(),
                PersuasionArgumentStrength.ExtremelyEasy => new TextObject("{=CLRIExEs01}Extremely easy").ToString(),
                _ => new TextObject("{=CLRINrm001}Normal").ToString()
            };
        }

        /// <summary>
        /// Formats PersuasionModel-derived success (and optionally crit fail) chance for tooltip.
        /// Uses current campaign persuasion difficulty. Returns e.g. "~42% success" or "~42% success, 8% crit fail".
        /// </summary>
        private static string FormatChanceFromModel(PersuasionArgumentStrength strength)
        {
            var (successChance, critSuccessChance, critFailChance, failChance) = GetChancesForArgumentStrength(strength);
            int successPct = MathF.Round(successChance * 100f);
            int critSuccessPct = MathF.Round(critSuccessChance * 100f);
            int critFailPct = MathF.Round(critFailChance * 100f);
            int failPct = MathF.Round(failChance * 100f);

            return $"\n   ~{critSuccessPct}/{successPct}% {CritFailLocalized}/{SuccessLocalized}\n   ~{critFailPct}/{failPct}% {CritFailLocalized}/{FailLocalized}";
        }

        private static string SuccessLocalized => new TextObject("{=CLRIScsS01}success").ToString();
        private static string FailLocalized => new TextObject("{=CLRIFail01}fail").ToString();
        private static string CritFailLocalized => new TextObject("{=CLRICriT01}crit").ToString();

        /// <summary>
        /// Task 0 in TW code:
        /// "Can I trust you enough to even discuss this?"
        /// Based on relationship with the player. Game uses GetUnmodifiedClanLeaderRelationshipWithPlayer (base relation);
        /// we use current relation (GetHeroRelation) so tooltip may differ slightly from in-conversation if relation was modified.
        /// </summary>
        public static PersuasionArgumentStrength GetTrustOpeningStrength(float relationshipWithPlayer)
        {
            if (relationshipWithPlayer <= -10f)
                return PersuasionArgumentStrength.VeryHard;

            if (relationshipWithPlayer <= 0f)
                return PersuasionArgumentStrength.Hard;

            if (relationshipWithPlayer >= 20f)
                return PersuasionArgumentStrength.Easy;

            return PersuasionArgumentStrength.Normal;
        }

        /// <summary>
        /// Task 1 in TW code:
        /// "What about my oath to my current liege?"
        /// Mirrors the base difficulty selection from the TW method.
        /// </summary>
        public static PersuasionArgumentStrength GetOathStrength(
            bool lordIsEnemyOfCurrentLiege,
            bool hasPoliticsAbuseOfPowerLog,
            int lordHonor,
            int lordMercy,
            bool hasPoliticsShowedWeaknessLog,
            int newLiegeMercy,
            int lordEgalitarian,
            int lordOligarchic,
            int newLiegeEgalitarian,
            int newLiegeOligarchic,
            int newLiegeAuthoritarian)
        {
            if (lordIsEnemyOfCurrentLiege && hasPoliticsAbuseOfPowerLog)
                return PersuasionArgumentStrength.Easy;

            if (lordHonor > 0)
                return PersuasionArgumentStrength.VeryHard;

            if ((lordHonor + lordMercy) < 0 && hasPoliticsShowedWeaknessLog)
                return PersuasionArgumentStrength.Easy;

            if (lordMercy > 0 && newLiegeMercy < 0)
                return PersuasionArgumentStrength.Easy;

            if ((lordEgalitarian > 0 && newLiegeOligarchic > 0) || newLiegeAuthoritarian > 0)
                return PersuasionArgumentStrength.Easy;

            if ((lordOligarchic > 0 && newLiegeEgalitarian > 0) || newLiegeAuthoritarian > 0)
                return PersuasionArgumentStrength.Easy;

            return PersuasionArgumentStrength.Normal;
        }

        /// <summary>
        /// Task 2 in TW code:
        /// "Why should I betray someone I've stood with?"
        /// Mirrors the base difficulty selection from the TW method.
        /// 
        /// Note:
        /// The culture-flavored extra line in TW does not change the enum strength,
        /// so it is intentionally not represented here.
        /// </summary>
        public static PersuasionArgumentStrength GetLoyaltyStrength(
            bool hasPoliticsSlightedClanLog,
            bool lordIsEnemyOfNewLiege,
            bool lordIsFriendOfCurrentLiege,
            int lordEgalitarian,
            int currentLiegeEgalitarian,
            int lordOligarchic,
            int currentLiegeOligarchic,
            int lordAuthoritarian,
            int currentLiegeAuthoritarian,
            int lordMercy,
            int currentLiegeMercy,
            int lordHonor,
            int currentLiegeHonor)
        {
            if (hasPoliticsSlightedClanLog)
                return PersuasionArgumentStrength.Hard;

            if (lordIsEnemyOfNewLiege)
                return PersuasionArgumentStrength.VeryEasy;

            if (lordIsFriendOfCurrentLiege)
                return PersuasionArgumentStrength.VeryHard;

            bool samePoliticalOutlook =
                (lordEgalitarian > 0 && currentLiegeEgalitarian > 0) ||
                (lordOligarchic > 0 && currentLiegeOligarchic > 0) ||
                (lordAuthoritarian > 0 && currentLiegeAuthoritarian > 0);

            if (samePoliticalOutlook)
                return PersuasionArgumentStrength.Hard;

            bool sameMoralOutlook =
                (lordMercy > 0 && currentLiegeMercy > 0) ||
                (lordHonor > 0 && currentLiegeHonor > 0);

            if (sameMoralOutlook)
                return PersuasionArgumentStrength.Hard;

            return PersuasionArgumentStrength.Normal;
        }

        /// <summary>
        /// Task 4 in TW code:
        /// "Is it in my interest to change sides now?"
        /// Mirrors the base difficulty selection from the TW method.
        /// </summary>
        public static PersuasionArgumentStrength GetSelfInterestStrength(
            float newLiegeClanRenown,
            bool newLiegeIsPlayer,
            int newLiegeFactionSettlementCount,
            int currentLiegeFactionSettlementCount)
        {
            if (newLiegeClanRenown < 1000f && newLiegeIsPlayer)
                return PersuasionArgumentStrength.VeryHard;

            if (newLiegeFactionSettlementCount * 3 < currentLiegeFactionSettlementCount)
                return PersuasionArgumentStrength.VeryHard;

            if (newLiegeFactionSettlementCount < currentLiegeFactionSettlementCount)
                return PersuasionArgumentStrength.Hard;

            return PersuasionArgumentStrength.Normal;
        }

        /// <summary>
        /// Optional helper:
        /// Produces one combined "overall" strength from the four task strengths.
        /// This is NOT taken from TW code directly; it is just a utility for mods.
        /// It uses the full enum range including ExtremelyHard / ExtremelyEasy.
        /// </summary>
        public static PersuasionArgumentStrength GetOverallStrength(
            PersuasionArgumentStrength trustStrength,
            PersuasionArgumentStrength oathStrength,
            PersuasionArgumentStrength loyaltyStrength,
            PersuasionArgumentStrength selfInterestStrength)
        {
            int total =
                ToScore(trustStrength) +
                ToScore(oathStrength) +
                ToScore(loyaltyStrength) +
                ToScore(selfInterestStrength);

            int average = (int)MathF.Round(total / 4.0);
            return FromScore(average);
        }

        private static int ToScore(PersuasionArgumentStrength strength)
        {
            return strength switch
            {
                PersuasionArgumentStrength.ExtremelyHard => -3,
                PersuasionArgumentStrength.VeryHard => -2,
                PersuasionArgumentStrength.Hard => -1,
                PersuasionArgumentStrength.Normal => 0,
                PersuasionArgumentStrength.Easy => 1,
                PersuasionArgumentStrength.VeryEasy => 2,
                PersuasionArgumentStrength.ExtremelyEasy => 3,
                _ => 0
            };
        }

        private static PersuasionArgumentStrength FromScore(int score)
        {
            if (score <= -3) return PersuasionArgumentStrength.ExtremelyHard;
            if (score == -2) return PersuasionArgumentStrength.VeryHard;
            if (score == -1) return PersuasionArgumentStrength.Hard;
            if (score == 0) return PersuasionArgumentStrength.Normal;
            if (score == 1) return PersuasionArgumentStrength.Easy;
            if (score == 2) return PersuasionArgumentStrength.VeryEasy;
            return PersuasionArgumentStrength.ExtremelyEasy;
        }
    }
}
