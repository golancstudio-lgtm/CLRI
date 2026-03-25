# Changelog – Clan Loyalty and Recruitment Intel (CLRI)

All notable changes to this mod are documented here.

---

## [v1.0.0.0] – Initial release

### Added

- **Encyclopedia – Hero page**  
  For clan leaders who are not faction leaders, a new stat **"Defection chance"** is shown. It displays the overall difficulty (Extremely easy → Extremely hard) with color-coding (green = easier, orange/red = harder). If the player has not met the hero, the value shows **"???"**.

- **Encyclopedia – Clan page**  
  The same **"Defection chance"** stat is shown for the clan leader on the Clan page, with the same rules (only for clan leaders, not faction leaders; "???" if not met).

- **Encyclopedia – Defection tooltip on hover**  
  Hovering the defection stat on Hero or Clan pages shows a tooltip with:
  - Overall defection chance
  - **Trust** (relation with the player) and approximate success/crit/fail chances
  - **Oath** (oath to current liege) and chances
  - **Loyalty** (ties to current liege) and chances
  - **Self-interest** (your faction vs theirs) and chances  
  Chances are derived from the game’s PersuasionModel and the player’s campaign persuasion difficulty (Very Easy / Easy / Realistic). If the lord has not been met, the tooltip says "You must meet clan leader first." or "You must meet hero first." as appropriate.

- **Encyclopedia – Defection value styling**  
  The defection value text uses a dedicated brush so color markup (green/orange/red by difficulty) renders correctly even when other mods override the default Encyclopedia stat brush.

- **Conversation – Defection option text**  
  For the three defection-related dialogue options (request enemy to change sides, request neutral to change sides, suggest treason), the option text now appends the overall defection chance in parentheses (e.g. "Hard"). The appended text is color-coded (green/orange/red) via RichText.

- **Conversation – Defection tooltip in dialogue**  
  When these defection options are added, the game’s hint text is set to the full defection breakdown (Trust, Oath, Loyalty, Self-interest and approximate success/crit/fail chances). The same breakdown is shown in dialogue as in the Encyclopedia.

- **Conversation – Hint on hover when option is enabled**  
  Vanilla only shows the hint when the option is disabled. CLRI shows the defection hint on hover for these options even when the option is enabled, so the player can see the breakdown before clicking.

- **Conversation – RichText in option text**  
  Conversation option buttons use a RichTextWidget so the color-coded defection difficulty in the option text (e.g. "(Hard)") is rendered correctly.

- **Defection calculation logic**  
  A helper (`DefectionPersuasionStrengthCalculator`) mirrors the game’s defection persuasion logic:
  - **Trust**: from relation with the player (thresholds at -10, 0, 20).
  - **Oath**: from lord vs current liege (enemy + abuse of power, honor, mercy, politics logs, egalitarian/oligarchic/authoritarian traits).
  - **Loyalty**: from politics slighted log, lord vs new liege enemy, friendship with current liege, political/moral alignment with current liege.
  - **Self-interest**: from player clan renown, whether new liege is the player, and faction settlement counts.  
  Overall strength is an average of the four, and success/crit/fail chances use the campaign’s PersuasionModel and persuasion difficulty.

- **Localization**  
  New strings for: "Defection chance", difficulty labels (Extremely easy → Extremely hard), tooltip labels, "You must meet clan leader/hero first.", and success/fail/crit terms. All use `{=CLRI...}` tags for translation.

- **GUI brushes**  
  Custom brush styles for CLRI defection colors (green → red) for:
  - Conversation option text
  - Tooltip description text
  - Encyclopedia stat value text (including a fallback brush so colors work when the base Encyclopedia brush is overridden).

### Technical

- **Harmony**  
  All changes are applied via Harmony (`golancstudio.clri`), with no save format or core game logic changes.
- **Patches**  
  - `EncyclopediaHeroPageVMPatch`: adds defection stat in Hero page `RefreshValues`.
  - `EncyclopediaClanPageVMPatch`: adds defection stat in Clan page `Refresh`.
  - `EncyclopediaDefectionUiPatch`: brush swap and hover tooltip for defection value on Encyclopedia (Widget `OnLateUpdate`, `OnHoverBegin`, `OnHoverEnd`).
  - `PersuasionDialogPatch`: transpiler on `LordDefectionCampaignBehavior.AddLordDefectionPersuasionOptions` to inject overall defection text and tooltip for the three defection option IDs.
  - `ConversationOptionHintPatch`: Widget `OnHoverBegin` to show hint for defection options when enabled.
  - `ConversationOptionRichTextPatch`: `ConversationScreenButtonWidget.OnLateUpdate` to replace option TextWidget with RichTextWidget for color markup.
- **Dependencies**  
  Bannerlord.Harmony, Native, SandBoxCore, Sandbox, StoryMode, CustomBattle. Singleplayer only.

---

*Format inspired by [Keep a Changelog](https://keepachangelog.com/).*
