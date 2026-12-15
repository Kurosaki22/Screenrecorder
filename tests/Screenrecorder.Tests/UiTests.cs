using System.Xml.Linq;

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
}
