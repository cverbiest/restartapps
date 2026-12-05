using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace DevWorkspaceLauncher.WinUI;

/// <summary>
/// Copying from a grid: the toolbar's Copy menu and the same menu on a right-click, with one entry per
/// useful column ("Copy computer") and Copy rows (every column, tab-separated, so it pastes into a
/// spreadsheet as cells). Ctrl+C in the grid copies the rows. Always the selected rows, in grid order.
/// </summary>
internal static class CopyMenu
{
    /// <param name="list">The grid.</param>
    /// <param name="toolbarMenu">The flyout of the toolbar's Copy button.</param>
    /// <param name="values">The menu entries: what to call the column ("name") and its value.</param>
    /// <param name="row">Every column shown, for Copy rows.</param>
    public static void Attach<T>(ListView list, MenuFlyout toolbarMenu, (string Label, Func<T, string> Value)[] values, Func<T, string>[] row)
    {
        Fill(toolbarMenu, list, values, row);

        var contextMenu = new MenuFlyout();
        Fill(contextMenu, list, values, row);
        list.ContextRequested += (_, args) =>
        {
            // A right-click on a row that isn't selected copies that row, as Explorer does.
            if ((args.OriginalSource as FrameworkElement)?.DataContext is T clicked && !list.SelectedItems.Contains(clicked))
            {
                list.SelectedItems.Clear();
                list.SelectedItems.Add(clicked);
            }

            if (args.TryGetPosition(list, out var point))
            {
                contextMenu.ShowAt(list, new FlyoutShowOptions { Position = point });
            }
            else
            {
                contextMenu.ShowAt(args.OriginalSource as FrameworkElement ?? list);
            }

            args.Handled = true;
        };

        // Scoped to the grid, so Ctrl+C in the search box still copies its text.
        var ctrlC = new KeyboardAccelerator { Key = VirtualKey.C, Modifiers = VirtualKeyModifiers.Control, ScopeOwner = list };
        ctrlC.Invoked += (_, args) =>
        {
            Copy<T>(list, "rows", item => string.Join('\t', row.Select(column => Clean(column(item)))));
            args.Handled = true;
        };
        list.KeyboardAccelerators.Add(ctrlC);
        list.KeyboardAcceleratorPlacementMode = KeyboardAcceleratorPlacementMode.Hidden;
    }

    private static void Fill<T>(MenuFlyout menu, ListView list, (string Label, Func<T, string> Value)[] values, Func<T, string>[] row)
    {
        foreach (var (label, value) in values)
        {
            var item = new MenuFlyoutItem { Text = $"Copy {label}" };
            item.Click += (_, _) => Copy(list, label, value);
            menu.Items.Add(item);
        }

        menu.Items.Add(new MenuFlyoutSeparator());
        var rows = new MenuFlyoutItem
        {
            Text = "Copy rows",
            Icon = new FontIcon { Glyph = "" },
            KeyboardAcceleratorTextOverride = "Ctrl+C"
        };
        rows.Click += (_, _) => Copy<T>(list, "rows", item => string.Join('\t', row.Select(column => Clean(column(item)))));
        menu.Items.Add(rows);
    }

    private static void Copy<T>(ListView list, string label, Func<T, string> value)
    {
        var selected = list.Items.OfType<T>().Where(item => list.SelectedItems.Contains(item)).ToList();
        if (selected.Count == 0)
        {
            App.State.LogMessage("Nothing selected.");
            return;
        }

        var lines = selected.Select(value).ToList();
        Clipboard.Copy(string.Join(Environment.NewLine, lines));
        App.State.LogMessage(lines.Count == 1
            ? $"Copied to the clipboard: {FirstLine(lines[0])}"
            : $"Copied the {label} of {lines.Count} rows to the clipboard.");
    }

    /// <summary>A tab or line break inside a cell would split it in a spreadsheet.</summary>
    private static string Clean(string? text) =>
        (text ?? string.Empty).Replace('\t', ' ').Replace("\r", string.Empty).Replace('\n', ' ');

    private static string FirstLine(string text)
    {
        var line = text.Split('\n')[0].TrimEnd('\r');
        return line.Length == text.Length ? text : $"{line} …";
    }
}
