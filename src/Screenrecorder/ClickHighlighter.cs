using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Screenrecorder;

/// <summary>
/// Ring around the mouse while a button is down, fading out after release. A click-through overlay that is
/// deliberately NOT excluded from capture, so it ends up in the video.
/// shortcut: not visible when a single window is recorded (that capture ignores other windows), and swapped
/// mouse buttons are not treated specially; revisit if users ask.
/// </summary>
public sealed class ClickHighlighter
{
    const int VkLButton = 0x01, VkRButton = 0x02, VkMButton = 0x04;

    readonly Settings settings;
    readonly Color color;
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(10) };
    readonly Dictionary<int, Ring> held = [];
    readonly List<Ring> fading = [];

    public ClickHighlighter(Settings settings)
    {
        this.settings = settings;
        color = Settings.TryParseColor(settings.ClickColor, out var c) ? c : Color.FromRgb(0xFF, 0xD6, 0x0A);
        timer.Tick += (_, _) => Poll();
    }

    public void Start() => timer.Start();

    public void Stop()
    {
        timer.Stop();
        foreach (var ring in held.Values.Concat(fading)) ring.Close();
        held.Clear();
        fading.Clear();
    }

    void Poll()
    {
        var (x, y) = Native.CursorPos();
        foreach (var vk in new[] { VkLButton, VkRButton, VkMButton })
        {
            var down = (Native.GetAsyncKeyState(vk) & 0x8000) != 0;
            if (down && !held.TryGetValue(vk, out _))
                held[vk] = new Ring(color, settings.ClickSize);
            else if (!down && held.Remove(vk, out var ring))
            {
                fading.Add(ring);
                ring.FadeOut(settings.ClickDurationMs, () => fading.Remove(ring));
            }
        }
        foreach (var ring in held.Values) ring.MoveTo(x, y); // follows the pointer while dragging
    }

    sealed class Ring : Window
    {
        readonly int size;

        public Ring(Color color, int size)
        {
            this.size = size;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            Left = Top = -32000;
            Width = Height = 1;
            Content = new Ellipse
            {
                Stroke = new SolidColorBrush(color), StrokeThickness = Math.Max(3, size / 12.0),
                Fill = new SolidColorBrush(Color.FromArgb(0x40, color.R, color.G, color.B)),
                Margin = new Thickness(2),
            };
            // Before the first Show: a hit-testable window would swallow the mouse-up and break clicks and drags.
            SourceInitialized += (_, _) => Native.MakeClickThrough(new WindowInteropHelper(this).Handle);
            Show();
            var (x, y) = Native.CursorPos();
            MoveTo(x, y);
        }

        public void MoveTo(int x, int y) =>
            Native.SetWindowRect(new WindowInteropHelper(this).Handle, new PixelRect(x - size / 2, y - size / 2, size, size));

        public void FadeOut(int ms, Action done)
        {
            var fade = new DoubleAnimation(Opacity, 0, TimeSpan.FromMilliseconds(ms));
            fade.Completed += (_, _) => { done(); Close(); };
            BeginAnimation(OpacityProperty, fade);
        }
    }
}
