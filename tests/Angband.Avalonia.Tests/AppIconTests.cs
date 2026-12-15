using Angband.Avalonia.Views;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;

namespace Angband.Avalonia.Tests;

/// <summary>The game's icon: on every window, in the program, and the Linux desktop entry (install-desktop).</summary>
public class AppIconTests
{
    [AvaloniaFact]
    public void EveryWindow_WearsTheIcon()
    {
        // Every window class the game has, made and shown: App.axaml's style gives each the icon.
        var windowTypes = typeof(MainWindow).Assembly.GetTypes()
            .Where(t => typeof(Window).IsAssignableFrom(t) && !t.IsAbstract && t.GetConstructor(Type.EmptyTypes) is not null)
            .ToList();
        Assert.True(windowTypes.Count >= 10, $"only {windowTypes.Count} window types found");
        foreach (var type in windowTypes)
        {
            var window = (Window)Activator.CreateInstance(type)!;
            Assert.True(window.Icon is not null, $"{type.Name} has no icon");
        }
    }

    [Fact]
    public void TheProgram_CarriesThePictureForTheDesktopEntry()
    {
        using var png = typeof(DesktopEntry).Assembly.GetManifestResourceStream("AppIcon.png");
        Assert.NotNull(png);
        var header = new byte[8];
        png.ReadExactly(header);
        Assert.Equal(new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A }, header);
    }

    [Fact]
    public void TheEntry_RunsTheGame_WithItsIcon_AndMatchesItsWindow()
    {
        var lines = DesktopEntry.Text("/opt/AVABand/AVABand", "/home/me/.local/share/icons/hicolor/512x512/apps/avaband.png").Split('\n');
        Assert.Equal("[Desktop Entry]", lines[0]);
        Assert.Contains("Name=AVABand", lines);
        Assert.Contains("Exec=\"/opt/AVABand/AVABand\"", lines);
        Assert.Contains("TryExec=/opt/AVABand/AVABand", lines);
        Assert.Contains("Icon=/home/me/.local/share/icons/hicolor/512x512/apps/avaband.png", lines);
        Assert.Contains("Categories=Game;RolePlaying;", lines);
        Assert.Contains("StartupWMClass=AVABand", lines);
    }

    [Theory]
    [InlineData("/opt/My Games/AVABand", "\"/opt/My Games/AVABand\"")]
    [InlineData("/opt/a\"b/AVABand", "\"/opt/a\\\\\"b/AVABand\"")]
    [InlineData("/opt/$HOME/AVABand", "\"/opt/\\\\$HOME/AVABand\"")]
    [InlineData("/opt/100%/AVABand", "\"/opt/100%%/AVABand\"")]
    public void Exec_QuotesThePath_AsTheSpecSays(string path, string expected) =>
        Assert.Equal(expected, DesktopEntry.Quote(path));

    [Fact]
    public void Install_WritesTheEntryAndIcon_AndUninstallTakesThemAway()
    {
        var home = Directory.CreateTempSubdirectory();
        try
        {
            var written = DesktopEntry.Install(home.FullName, "/opt/AVABand/AVABand", [1, 2, 3]);
            Assert.Equal([Path.Combine(home.FullName, "applications", "avaband.desktop"),
                          Path.Combine(home.FullName, "icons", "hicolor", "512x512", "apps", "avaband.png")], written);
            Assert.Contains("Icon=" + written[1], File.ReadAllText(written[0]));
            DesktopEntry.Install(home.FullName, "/elsewhere/AVABand", [4]);       // after moving: replaced
            Assert.Contains("TryExec=/elsewhere/AVABand", File.ReadAllText(written[0]));
            Assert.Equal(written, DesktopEntry.Uninstall(home.FullName));
            Assert.Empty(DesktopEntry.Uninstall(home.FullName));
        }
        finally { home.Delete(recursive: true); }
    }

    [Fact]
    public void TheCommands_AreRecognised_AndTheDataFolderIsXdgs()
    {
        Assert.True(DesktopEntry.IsCommand(["install-desktop"]));
        Assert.True(DesktopEntry.IsCommand(["UNINSTALL-DESKTOP"]));
        Assert.False(DesktopEntry.IsCommand(["--seed"]));
        Assert.False(DesktopEntry.IsCommand([]));
        Assert.Equal("/data", DesktopEntry.DataHome("/data", "/home/me"));
        Assert.Equal(Path.Combine("/home/me", ".local", "share"), DesktopEntry.DataHome(null, "/home/me"));
        Assert.Equal(Path.Combine("/home/me", ".local", "share"), DesktopEntry.DataHome("relative", "/home/me"));
    }
}
