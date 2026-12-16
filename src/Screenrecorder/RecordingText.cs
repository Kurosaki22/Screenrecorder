using Screenrecorder.Resources;

namespace Screenrecorder;

/// <summary>Texts of the main window and mini bar.</summary>
public static class RecordingText
{
    public static string Time(TimeSpan t) => $"{t:hh\\:mm\\:ss}";

    public static string Size(long bytes) => $"{bytes / (1024.0 * 1024.0):0.0} MB";

    public static string Area(AreaMode mode, PixelRect region) => mode switch
    {
        AreaMode.PrimaryScreen => Strings.PrimaryScreen,
        AreaMode.SecondaryScreen => Strings.SecondaryScreen,
        AreaMode.AllScreens => Strings.AllScreens,
        AreaMode.Window => Strings.WindowShort,
        _ => $"{region.Width}×{region.Height}",
    };
}
