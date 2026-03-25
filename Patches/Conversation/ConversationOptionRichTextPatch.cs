using System;
using System.Collections;
using System.Collections.Generic;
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
    [HarmonyPatch(typeof(ConversationScreenButtonWidget), "OnLateUpdate")]
    internal static class ConversationOptionRichTextPatch
    {
        private static void Postfix(ConversationScreenButtonWidget __instance, float dt)
        {
            try
            {
                var answerList = __instance.AnswerList;
                if (answerList == null)
                    return;

                for (int i = 0; i < answerList.ChildCount; i++)
                {
                    var panel = answerList.GetChild(i) as ConversationOptionListPanel;
                    if (panel == null)
                        continue;

                    var button = panel.OptionButtonWidget;
                    if (button == null)
                        continue;

                    ReplaceTextWidgetWithRichText(button);
                }
            }
            catch
            {
                // ignore UI errors
            }
        }

        /// <summary>
        /// Finds the first TextWidget in the button's descendants and replaces it with a RichTextWidget
        /// so that span/color markup in the option text is rendered.
        /// </summary>
        private static void ReplaceTextWidgetWithRichText(Widget button)
        {
            var oldWidget = FindFirstTextWidget(button);
            if (oldWidget == null)
                return;

            // Replace the first TextWidget (the one showing the option text)
            var parent = oldWidget.ParentWidget;
            if (parent == null)
                return;

            var context = oldWidget.Context;
            if (context == null)
                return;

            int index = parent.GetChildIndex(oldWidget);
            string currentText = oldWidget.Text ?? "";

            var richWidget = new RichTextWidget(context)
            {
                Text = currentText,
                Id = oldWidget.Id,
                WidthSizePolicy = oldWidget.WidthSizePolicy,
                HeightSizePolicy = oldWidget.HeightSizePolicy,
                HorizontalAlignment = oldWidget.HorizontalAlignment,
                VerticalAlignment = oldWidget.VerticalAlignment,
                MarginLeft = oldWidget.MarginLeft,
                MarginRight = oldWidget.MarginRight,
                MarginTop = oldWidget.MarginTop,
                MarginBottom = oldWidget.MarginBottom,
                Brush = oldWidget.Brush
            };

            parent.RemoveChild(oldWidget);
            parent.AddChildAtIndex(richWidget, index);
        }

        private static TextWidget? FindFirstTextWidget(Widget root)
        {
            // Prefer the game's helper when available (some reference assemblies omit it).
            try
            {
                var mi = root.GetType().GetMethod(
                    "FindChildrenWithType",
                    new[] { typeof(bool) });

                if (mi != null && mi.IsGenericMethodDefinition)
                {
                    var generic = mi.MakeGenericMethod(typeof(TextWidget));
                    if (generic.Invoke(root, new object[] { true }) is IEnumerable enumerable)
                    {
                        foreach (object? o in enumerable)
                        {
                            if (o is TextWidget tw)
                                return tw;
                        }
                    }
                }
            }
            catch
            {
                // ignore and fall back
            }

            // Fallback: manual DFS using public widget tree APIs.
            var stack = new Stack<Widget>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                var w = stack.Pop();
                if (w is TextWidget tw)
                    return tw;

                int count = w.ChildCount;
                for (int i = count - 1; i >= 0; i--)
                {
                    var child = w.GetChild(i);
                    if (child != null)
                        stack.Push(child);
                }
            }

            return null;
        }
    }
}
