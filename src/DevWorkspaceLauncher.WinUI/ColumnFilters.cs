using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace DevWorkspaceLauncher.WinUI;

/// <summary>Filter values shared by the grids.</summary>
internal static class ColumnFilter
{
    /// <summary>The Pin column's values.</summary>
    public static string Pinned(bool favorite) => favorite ? "Pinned" : "Not pinned";
}

/// <summary>
/// Filter buttons on a grid's column headers: a funnel next to each header (a SortHeader button, see
/// <see cref="ColumnSort{T}"/>) opens a menu of the values that column holds, plus "All". Picking one
/// shows only the rows with that value; the funnel takes the accent colour meanwhile, so a filtered
/// grid is noticed. Filters on several columns all apply.
/// </summary>
internal sealed class ColumnFilters<T>
{
    /// <summary>What a row shows as an empty value in the menu.</summary>
    public const string None = "(none)";

    private readonly Filter[] _filters;

    /// <param name="refresh">Rebuilds the grid; it calls <see cref="Apply"/> on its rows.</param>
    /// <param name="columns">Each header with its column's name (for the tooltip) and the value to filter on.</param>
    public ColumnFilters(Action refresh, params (Button Header, string Column, Func<T, string?> Value)[] columns)
    {
        _filters = columns.Select(column => new Filter(column.Header, column.Column, column.Value, refresh)).ToArray();
    }

    /// <summary>The rows every filter lets through; also notes each column's values for its menu.</summary>
    public IEnumerable<T> Apply(IEnumerable<T> rows)
    {
        var all = rows.ToList();
        foreach (var filter in _filters)
        {
            filter.Values = all.Select(filter.ValueOf).Distinct(StringComparer.CurrentCultureIgnoreCase)
                .Order(StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        return all.Where(row => _filters.All(filter => filter.Lets(row)));
    }

    private sealed class Filter
    {
        private readonly Button _funnel;
        private readonly string _column;
        private readonly Func<T, string?> _value;
        private readonly Action _refresh;

        /// <summary>The picked value; null shows every row.</summary>
        private string? _selected;

        public IReadOnlyList<string> Values { get; set; } = [];

        public Filter(Button header, string column, Func<T, string?> value, Action refresh)
        {
            _column = column;
            _value = value;
            _refresh = refresh;
            _funnel = new Button
            {
                Style = (Style)Application.Current.Resources["ColumnFilterButton"],
                Content = new FontIcon { Glyph = "", FontSize = 12 }
            };

            var menu = new MenuFlyout { Placement = Microsoft.UI.Xaml.Controls.Primitives.FlyoutPlacementMode.BottomEdgeAlignedLeft };
            menu.Opening += (_, _) => FillMenu(menu);
            _funnel.Flyout = menu;
            Show();

            // The header has no parent yet while the page is being constructed; it has once loaded.
            header.Loaded += (_, _) => PlaceNextTo(header);
        }

        public string ValueOf(T row) => _value(row) is { Length: > 0 } value ? value : None;

        public bool Lets(T row) => _selected is null || string.Equals(ValueOf(row), _selected, StringComparison.CurrentCultureIgnoreCase);

        /// <summary>Puts the header and the funnel together in a two-column grid, where the header was.</summary>
        private void PlaceNextTo(Button header)
        {
            // Moving the header loads it again; once placed, it stays.
            if (_funnel.Parent is not null
                || (header.Parent ?? VisualTreeHelper.GetParent(header)) is not Panel parent)
            {
                return;
            }

            var index = parent.Children.IndexOf(header);
            parent.Children.RemoveAt(index);

            var cell = new Grid { ColumnDefinitions = { new() { Width = new GridLength(1, GridUnitType.Star) }, new() { Width = GridLength.Auto } } };
            Grid.SetColumn(cell, Grid.GetColumn(header));
            Grid.SetColumn(header, 0);
            Grid.SetColumn(_funnel, 1);
            cell.Children.Add(header);
            cell.Children.Add(_funnel);
            parent.Children.Insert(index, cell);
        }

        /// <summary>"All", then the values the rows have now, plus the picked one should no row have it any more.</summary>
        private void FillMenu(MenuFlyout menu)
        {
            menu.Items.Clear();
            var values = _selected is not null && !Values.Contains(_selected, StringComparer.CurrentCultureIgnoreCase)
                ? [.. Values, _selected]
                : Values;
            menu.Items.Add(Item("All", null));
            menu.Items.Add(new MenuFlyoutSeparator());
            foreach (var value in values)
            {
                menu.Items.Add(Item(value, value));
            }
        }

        private RadioMenuFlyoutItem Item(string text, string? value)
        {
            var item = new RadioMenuFlyoutItem
            {
                Text = text,
                GroupName = $"{_column}Filter",
                IsChecked = string.Equals(_selected, value, StringComparison.CurrentCultureIgnoreCase)
            };
            item.Click += (_, _) =>
            {
                _selected = value;
                Show();
                _refresh();
            };
            return item;
        }

        private void Show()
        {
            var active = _selected is not null;
            ((FontIcon)_funnel.Content).Foreground = (Brush)Application.Current.Resources[
                active ? "AccentTextFillColorPrimaryBrush" : "TextFillColorTertiaryBrush"];
            var text = active ? $"Showing only {_column} {_selected}. Click to change." : $"Filter on {_column}.";
            ToolTipService.SetToolTip(_funnel, text);
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(_funnel, text);
        }
    }
}
