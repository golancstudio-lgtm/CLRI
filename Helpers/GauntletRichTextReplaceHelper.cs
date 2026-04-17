using System.Collections;
using System.Collections.Generic;
using TaleWorlds.GauntletUI.BaseTypes;

namespace CLRI.Helpers
{
    /// <summary>
    /// Swaps a <see cref="TextWidget"/> for a <see cref="RichTextWidget"/> at the same tree position so Gauntlet markup is rendered.
    /// </summary>
    internal static class GauntletRichTextReplaceHelper
    {
        /// <summary>
        /// Replaces <paramref name="oldWidget"/> with a <see cref="RichTextWidget"/> with the same layout and brush. Returns the new widget, or null if unchanged.
        /// </summary>
        internal static Widget? ReplaceTextWidgetWithRichText(TextWidget? oldWidget)
        {
            if (oldWidget == null)
                return null;

            var parent = oldWidget.ParentWidget;
            if (parent == null)
                return null;

            var context = oldWidget.Context;
            if (context == null)
                return null;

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
            return richWidget;
        }

        internal static TextWidget? FindFirstTextWidget(Widget root)
        {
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
