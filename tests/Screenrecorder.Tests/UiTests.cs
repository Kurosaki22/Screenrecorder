using System.Globalization;
using System.Xml.Linq;
using Screenrecorder.Resources;

namespace Screenrecorder.Tests;

public class UiTests
{
    static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";

    public static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(dir!.FullName, "Screenrecorder.slnx"))) dir = dir.Parent;
        return dir.FullName;
    }

    static IEnumerable<XElement> Palette(string theme) =>
        XDocument.Load(Path.Combine(RepoRoot(), "src", "Screenrecorder", "Themes", theme + ".xaml")).Root!.Elements();

    static List<string> Keys(string theme) =>
        Palette(theme).Select(e => (string)e.Attribute(X + "Key")!).Order(StringComparer.Ordinal).ToList();

    static string Color(string theme, string key)
    {
        var e = Palette(theme).Single(e => (string?)e.Attribute(X + "Key") == key);
        return (string?)e.Attribute("Color") ?? e.Value;
    }

    [Fact]
    public void Palettes_define_the_same_keys() => Assert.Equal(Keys("Dark"), Keys("Light"));

    [Fact]
    public void Dark_palette_is_medium_grey()
    {
        Assert.Equal("#3A3A3E", Color("Dark", "GroundBrush"));
        Assert.Equal("#3A3A3E", Color("Dark", "ContextMenuBackground"));
        Assert.Equal("#E4E4E8", Color("Dark", "AccentFillColorDefaultBrush"));
    }

    [Fact]
    public void Formats_time_and_size_like_the_bar_shows_them()
    {
        Assert.Equal("01:02:03", RecordingText.Time(new TimeSpan(1, 2, 3)));
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            Assert.Equal("0.9 MB", RecordingText.Size(943_718));
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    static List<string> ResxKeys(string file) =>
        XDocument.Load(Path.Combine(RepoRoot(), "src", "Screenrecorder", "Resources", file)).Root!.Elements("data")
            .Select(e => (string)e.Attribute("name")!).Order(StringComparer.Ordinal).ToList();

    [Fact]
    public void Area_label_shows_size_or_mode()
    {
        Assert.Equal("1280×720", RecordingText.Area(AreaMode.Region, new PixelRect(0, 0, 1280, 720)));
        Assert.Equal(Strings.AllScreens, RecordingText.Area(AreaMode.AllScreens, default));
        Assert.Equal(Strings.WindowShort, RecordingText.Area(AreaMode.Window, default));
    }

    [Fact]
    public void German_and_English_have_the_same_strings() => Assert.Equal(ResxKeys("Strings.resx"), ResxKeys("Strings.de.resx"));
}
