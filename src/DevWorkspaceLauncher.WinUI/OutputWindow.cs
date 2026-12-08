using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace DevWorkspaceLauncher.WinUI;

/// <summary>
/// Shows the output of the applications that capture it (<see cref="ApplicationAction.Output"/>): in the
/// activity log, or in an <see cref="OutputWindow"/>. Subscribed once, at start-up.
/// </summary>
internal static class OutputFollower
{
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(400);

    public static void Attach(AppState state, DispatcherQueue dispatcher) =>
        CapturedOutput.Started += run => dispatcher.TryEnqueue(() =>
        {
            if (run.App.Output == OutputCapture.Window)
            {
                OutputWindow.Show(state, run);
            }
            else
            {
                FollowInLog(state, dispatcher, run);
            }
        });

    /// <summary>Writes each new line to the log as "name: line", then the exit code, then deletes the files.</summary>
    private static void FollowInLog(AppState state, DispatcherQueue dispatcher, CapturedRun run)
    {
        var tail = new OutputTail(run.OutputPath);
        var timer = dispatcher.CreateTimer();
        timer.Interval = Interval;
        timer.Tick += (_, _) =>
        {
            var exitCode = CapturedOutput.ExitCode(run);
            foreach (var line in tail.ReadNew(final: exitCode is not null).Where(line => line.Trim().Length > 0))
            {
                state.LogMessage(LogCategory.Actions, $"{run.App.Name}: {line}");
            }

            if (exitCode is { } code)
            {
                timer.Stop();
                state.LogMessage(LogCategory.Actions, code == 0 ? $"{run.App.Name} finished." : $"Failed: {run.App.Name} ended with exit code {code}.");
                CapturedOutput.Delete(run);
            }
        };
        timer.Start();
    }
}

/// <summary>
/// The output of one run, live, in a window of its own that is not modal and stays open after the
/// program ends. The text can be selected and copied.
/// </summary>
internal sealed class OutputWindow : Window
{
    private const int LogicalWidth = 760;
    private const int LogicalHeight = 480;

    private readonly AppState _state;
    private readonly CapturedRun _run;
    private readonly OutputTail _tail;
    private readonly DispatcherQueueTimer _timer;
    private readonly TextBox _text;
    private readonly ScrollViewer _scroller;
    private readonly TextBlock _status;
    private readonly ProgressRing _progress = new() { Width = 16, Height = 16, IsActive = true };

    public static void Show(AppState state, CapturedRun run) => new OutputWindow(state, run).Activate();

    private OutputWindow(AppState state, CapturedRun run)
    {
        _state = state;
        _run = run;
        _tail = new OutputTail(run.OutputPath);

        Title = $"{run.App.Name} - output";
        SystemBackdrop = new MicaBackdrop();
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico"));

        _status = new TextBlock { Text = $"{run.App.Name} is running...", VerticalAlignment = VerticalAlignment.Center };
        var heading = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        heading.Children.Add(_progress);
        heading.Children.Add(_status);

        _text = new TextBox
        {
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.NoWrap,
            FontFamily = new FontFamily("Consolas"),
            BorderThickness = new Thickness(0),
            Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent)
        };
        _scroller = new ScrollViewer
        {
            Content = _text,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        var frame = new Border
        {
            Child = _scroller,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            BorderBrush = (Brush)Application.Current.Resources["CardStrokeColorDefaultBrush"],
            Background = (Brush)Application.Current.Resources["CardBackgroundFillColorDefaultBrush"]
        };

        var copy = new Button { Content = "Copy all" };
        copy.Click += (_, _) =>
        {
            Clipboard.Copy(_text.Text);
            copy.Content = "Copied";
        };
        var close = new Button { Content = "Close" };
        close.Click += (_, _) => Close();
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(copy);
        buttons.Children.Add(close);

        var root = new Grid { Padding = new Thickness(16), RowSpacing = 12 };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetRow(frame, 1);
        Grid.SetRow(buttons, 2);
        root.Children.Add(heading);
        root.Children.Add(frame);
        root.Children.Add(buttons);
        Content = root;

        Place();

        _timer = DispatcherQueue.CreateTimer();
        _timer.Interval = TimeSpan.FromMilliseconds(400);
        _timer.Tick += (_, _) => ReadMore();
        _timer.Start();

        Closed += (_, _) =>
        {
            _timer.Stop();
            if (CapturedOutput.ExitCode(_run) is not null)
            {
                CapturedOutput.Delete(_run);
            }
        };
    }

    /// <summary>Adds the new lines and follows the end, unless the user scrolled up to read.</summary>
    private void ReadMore()
    {
        var exitCode = CapturedOutput.ExitCode(_run);
        var lines = _tail.ReadNew(final: exitCode is not null);
        if (lines.Count > 0)
        {
            var atEnd = _scroller.VerticalOffset >= _scroller.ScrollableHeight - 4;
            _text.Text += (_text.Text.Length > 0 ? "\r" : string.Empty) + string.Join("\r", lines);
            if (atEnd)
            {
                _scroller.UpdateLayout();
                _scroller.ChangeView(null, _scroller.ScrollableHeight, null, disableAnimation: true);
            }
        }

        if (exitCode is { } code)
        {
            _timer.Stop();
            _progress.IsActive = false;
            _progress.Visibility = Visibility.Collapsed;
            _status.Text = code == 0 ? $"{_run.App.Name} finished." : $"{_run.App.Name} ended with exit code {code}.";
            if (code != 0)
            {
                _status.Foreground = (Brush)Application.Current.Resources["SystemFillColorCriticalBrush"];
            }

            _state.LogMessage(LogCategory.Actions, code == 0 ? $"{_run.App.Name} finished." : $"Failed: {_run.App.Name} ended with exit code {code}.");
        }
    }

    /// <summary>Centred on the display the mouse is on.</summary>
    private void Place()
    {
        var scale = GetDpiForWindow(WinRT.Interop.WindowNative.GetWindowHandle(this)) / 96.0;
        GetCursorPos(out var cursor);
        var area = DisplayArea.GetFromPoint(new Windows.Graphics.PointInt32(cursor.X, cursor.Y), DisplayAreaFallback.Primary).WorkArea;
        var width = Math.Min((int)(LogicalWidth * scale), area.Width);
        var height = Math.Min((int)(LogicalHeight * scale), area.Height);
        AppWindow.MoveAndResize(new Windows.Graphics.RectInt32(
            area.X + (area.Width - width) / 2,
            area.Y + (area.Height - height) / 2,
            width,
            height));
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct Point
    {
        public int X;
        public int Y;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool GetCursorPos(out Point point);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);
}
