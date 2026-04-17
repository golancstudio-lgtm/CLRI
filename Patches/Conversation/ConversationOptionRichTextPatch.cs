using CLRI.Helpers;
using HarmonyLib;
using TaleWorlds.GauntletUI.BaseTypes;
using TaleWorlds.MountAndBlade.GauntletUI.Widgets.Conversation;

namespace CLRI.Patches.Conversation
{
    /// <summary>
    /// Makes the conversation option text use a RichTextWidget so that markup (e.g. &lt;span style="..."&gt;) in the option text is rendered.
    /// The vanilla layout uses a TextWidget; we replace it with RichTextWidget when each option is added.
    /// Note: This is a runtime patch, not a transpiler — the widget type is defined in Gauntlet XML, so we swap the widget after creation.
    /// </summary>
    [HarmonyPatch(typeof(ConversationScreenButtonWidget), "OnNewOptionAdded")]
    internal static class ConversationOptionRichTextPatch
    {
        private static void Postfix(Widget parent, Widget child)
        {
            try
            {
                var panel = child as ConversationOptionListPanel;
                if (panel == null)
                    return;

                var button = panel.OptionButtonWidget;
                if (button == null)
                    return;

                var oldWidget = GauntletRichTextReplaceHelper.FindFirstTextWidget(button);
                _ = GauntletRichTextReplaceHelper.ReplaceTextWidgetWithRichText(oldWidget);
            }
            catch
            {
                // ignore UI errors
            }
        }
    }
}
