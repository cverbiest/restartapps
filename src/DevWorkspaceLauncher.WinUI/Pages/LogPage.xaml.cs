using System.Collections.Specialized;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace DevWorkspaceLauncher.WinUI.Pages;

/// <summary>
/// The full log, newest at the bottom; the banner only ever shows the latest entry. A type filter and a
/// search narrow what is shown; Copy always copies what is shown, Export saves what is shown or all of it,
/// Clear empties the log.
/// </summary>
public sealed partial class LogPage : Page
{
    /// <summary>The type chosen, kept while the app runs so coming back to the tab keeps it.</summary>
    private static int _typeIndex;

    public LogPage()
    {
        InitializeComponent();
        TypeChoice.ItemsSource = LogFilter.Choices.Select(choice => choice.Label).ToList();
        TypeChoice.SelectedIndex = _typeIndex;
        Filter();
    }

    private static AppState State => App.State;

    private LogFilter TypeFilter => LogFilter.Choices[Math.Max(0, TypeChoice.SelectedIndex)].Filter;

    private bool Filtered => Search.Text.Length > 0 || TypeFilter != LogFilter.All;

    /// <summary>The entries shown, oldest first.</summary>
    private IList<LogEntry> Shown => (IList<LogEntry>?)Lines.ItemsSource ?? [];

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        State.Log.CollectionChanged += Log_CollectionChanged;
        Filter();
        ScrollToEnd();
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        State.Log.CollectionChanged -= Log_CollectionChanged;
    }

    private void Log_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (Filtered || e.Action == NotifyCollectionChangedAction.Reset)
        {
            Filter();
        }

        ScrollToEnd();
    }

    private void Search_TextChanged(object sender, TextChangedEventArgs e)
    {
        Filter();
        ScrollToEnd();
    }

    private void Type_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _typeIndex = Math.Max(0, TypeChoice.SelectedIndex);
        Filter();
        ScrollToEnd();
    }

    /// <summary>The live log when nothing narrows it; else a snapshot of the matching entries.</summary>
    private void Filter()
    {
        if (Search is null || TypeChoice is null || Lines is null)
        {
            return;
        }

        var filter = TypeFilter;
        Lines.ItemsSource = Filtered
            ? State.Log.Where(entry => filter.Includes(entry) && ItemActions.Matches(Search.Text, entry.Text)).ToList()
            : State.Log;
        Heading.Text = Filtered ? $"Activity log ({Shown.Count} of {State.Log.Count})" : "Activity log";
        ExportShown.IsEnabled = Shown.Count > 0;
        ExportAll.IsEnabled = State.Log.Count > 0;
    }

    private void Copy_Click(object sender, RoutedEventArgs e)
    {
        var lines = Shown.ToList();
        if (lines.Count == 0)
        {
            State.LogMessage("No log entries shown to copy.");
            return;
        }

        Clipboard.Copy(string.Join(Environment.NewLine, lines.Select(entry => entry.Text)));
        State.LogMessage($"Copied {lines.Count} log entr{(lines.Count == 1 ? "y" : "ies")} to the clipboard.");
    }

    private async void ExportShown_Click(object sender, RoutedEventArgs e) => await ExportAsync(Shown.ToList(), "shown ");

    private async void ExportAll_Click(object sender, RoutedEventArgs e) => await ExportAsync(State.Log.ToList(), string.Empty);

    /// <summary>Asks where to save <paramref name="entries"/> and writes them there, tab-separated with dates.</summary>
    private async Task ExportAsync(IReadOnlyList<LogEntry> entries, string which)
    {
        var picker = new Windows.Storage.Pickers.FileSavePicker
        {
            SuggestedFileName = LogExport.SuggestedName(DateTime.Now),
            SuggestedStartLocation = Windows.Storage.Pickers.PickerLocationId.DocumentsLibrary
        };
        picker.FileTypeChoices.Add("Text, tab-separated", [".txt"]);
        picker.FileTypeChoices.Add("Tab-separated values", [".tsv"]);
        WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow));
        var file = await picker.PickSaveFileAsync();
        if (file is null)
        {
            return;
        }

        try
        {
            await File.WriteAllTextAsync(file.Path, LogExport.ToText(entries));
            State.LogMessage($"Exported {entries.Count} {which}log entr{(entries.Count == 1 ? "y" : "ies")} to {file.Path}.");
        }
        catch (Exception ex)
        {
            State.LogMessage($"Failed to export the log to {file.Path}: {ex.Message}");
        }
    }

    private async void Clear_Click(object sender, RoutedEventArgs e)
    {
        if (State.Log.Count == 0)
        {
            return;
        }

        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = $"Clear all {State.Log.Count} log entries?",
            Content = Filtered ? "This clears the whole log, not only the entries shown. Export it first to keep it." : "Export it first to keep it.",
            PrimaryButtonText = "Clear",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Close
        };
        if (await dialog.ShowAsync() == ContentDialogResult.Primary)
        {
            State.ClearLog();
        }
    }

    private void ScrollToEnd()
    {
        if (Lines.ItemsSource is IList<LogEntry> { Count: > 0 } lines)
        {
            Lines.ScrollIntoView(lines[^1]);
        }
    }
}
