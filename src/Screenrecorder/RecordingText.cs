namespace Screenrecorder;

/// <summary>Elapsed time and file size as shown while recording.</summary>
public static class RecordingText
{
    public static string Time(TimeSpan t) => $"{t:hh\\:mm\\:ss}";

    public static string Size(long bytes) => $"{bytes / (1024.0 * 1024.0):0.0} MB";
}
