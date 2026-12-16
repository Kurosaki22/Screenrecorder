using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Screenrecorder.Resources;

namespace Screenrecorder;

/// <summary>Small recording status/control bar docked to the capture area; never shows up in recordings.</summary>
public partial class MiniBar : Window
{
    const int GapPx = 6;
    static readonly Brush RecordingBrush = new SolidColorBrush(Color.FromRgb(0xC9, 0x3C, 0x42));
    static readonly Brush PausedBrush = new SolidColorBrush(Color.FromRgb(0xE4, 0xE4, 0xE8));
    static readonly Brush PausedGlyphBrush = new SolidColorBrush(Color.FromRgb(0x22, 0x22, 0x26));
    static readonly FontFamily IconFont = new("Segoe Fluent Icons, Segoe MDL2 Assets");

    // Top-to-bottom gradients that differ by one step in the bottom color only (see the heartbeat below).
    static readonly Brush[] HeartbeatBrushes = [PanelBrush(0x37), PanelBrush(0x38)];

    static Brush PanelBrush(byte bottomBlue) =>
        new LinearGradientBrush(Color.FromRgb(0x45, 0x45, 0x4A), Color.FromRgb(0x33, 0x33, bottomBlue), 90);

    readonly DispatcherTimer heartbeat = new() { Interval = TimeSpan.FromMilliseconds(30) };
    int beat;

    public event Action? PauseClicked, StopClicked;

    public MiniBar()
    {
        InitializeComponent();
        Panel.Background = HeartbeatBrushes[0];
        SourceInitialized += (_, _) => Native.ExcludeFromCapture(new WindowInteropHelper(this).Handle);
        // Windows Graphics Capture only delivers frames when something on the monitor changes, so on an idle screen a
        // recording would neither start nor end on time. An invisible 1-step color flip of this bar (which is itself
        // excluded from the capture) keeps frames coming; it is on the recorded monitor while recording.
        heartbeat.Tick += (_, _) => Panel.Background = HeartbeatBrushes[++beat % 2];
        IsVisibleChanged += (_, _) => heartbeat.IsEnabled = IsVisible;
    }

    /// <param name="waiting">Shown instead of time and size while there is no picture yet.</param>
    public void Update(bool paused, TimeSpan elapsed, long bytes, string? waiting, string pauseTooltip, string stopTooltip)
    {
        Badge.Background = paused ? PausedBrush : RecordingBrush;
        BadgeText.Text = paused ? "\uE769" : Strings.Recording;
        BadgeText.Foreground = paused ? PausedGlyphBrush : Brushes.White;
        BadgeText.FontSize = paused ? 14 : 11;
        if (paused) BadgeText.FontFamily = IconFont;
        else BadgeText.ClearValue(TextBlock.FontFamilyProperty);
        AutomationProperties.SetName(BadgeText, paused ? Strings.Paused : Strings.Recording);

        TimeText.Text = RecordingText.Time(elapsed);
        SizeText.Text = RecordingText.Size(bytes);
        WaitingText.Text = waiting;
        TimeText.Visibility = SizeText.Visibility = waiting is null ? Visibility.Visible : Visibility.Collapsed;
        WaitingText.Visibility = waiting is null ? Visibility.Collapsed : Visibility.Visible;

        PauseButton.Content = paused ? "\uE768" : "\uE769";
        PauseButton.ToolTip = pauseTooltip;
        StopButton.ToolTip = stopTooltip;
        AutomationProperties.SetName(PauseButton, pauseTooltip);
        AutomationProperties.SetName(StopButton, stopTooltip);
    }

    /// <summary>Shows the bar below-left of the anchor (screen pixels), or above/inside when there is no room.</summary>
    public void ShowAt(PixelRect anchor)
    {
        Show(); // lays out first so the physical size is known
        var hwnd = new WindowInteropHelper(this).Handle;
        var size = Native.GetWindowRect(hwnd);
        var (x, y) = MiniBarPlacement.Place(anchor, size.Width, size.Height, Native.WorkAreaFor(anchor), GapPx);
        Native.SetWindowRect(hwnd, size with { X = x, Y = y });
    }

    void Pause_Click(object sender, RoutedEventArgs e) => PauseClicked?.Invoke();

    void Stop_Click(object sender, RoutedEventArgs e) => StopClicked?.Invoke();
}
