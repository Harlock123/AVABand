using System.Text;

namespace Angband.Avalonia;

/// <summary>
/// The Linux desktop entry: <c>AVABand install-desktop</c> writes <c>avaband.desktop</c> and the icon under the
/// user's data folder (<c>$XDG_DATA_HOME</c>, else <c>~/.local/share</c>), so app launchers (Omarchy's included)
/// list the game with its icon and docks match its window to it; <c>uninstall-desktop</c> takes them away.
/// Nothing needs root. The entry points at the executable it was installed from, so after moving the game,
/// install again. Pure file work, so it is testable; <see cref="Program"/> runs it before any window opens.
/// </summary>
public static class DesktopEntry
{
    public const string Id = "avaband";
    public const string InstallCommand = "install-desktop", UninstallCommand = "uninstall-desktop";

    /// <summary>The window's class (Avalonia's X11 WM_CLASS is the assembly's name), so the entry and the window are one app.</summary>
    public const string WindowClass = "AVABand";

    /// <summary>True for the desktop entry's own commands.</summary>
    public static bool IsCommand(IReadOnlyList<string> args) =>
        args.Count > 0 && args[0].ToLowerInvariant() is InstallCommand or UninstallCommand;

    /// <summary>Where the user's applications and icons live: <c>$XDG_DATA_HOME</c> (if absolute), else <c>~/.local/share</c>.</summary>
    public static string DataHome(string? xdgDataHome, string home) =>
        !string.IsNullOrWhiteSpace(xdgDataHome) && Path.IsPathRooted(xdgDataHome) ? xdgDataHome : Path.Combine(home, ".local", "share");

    public static string EntryPath(string dataHome) => Path.Combine(dataHome, "applications", Id + ".desktop");
    public static string IconPath(string dataHome) => Path.Combine(dataHome, "icons", "hicolor", "512x512", "apps", Id + ".png");

    /// <summary>The .desktop file for the game at <paramref name="executable"/>, its icon at <paramref name="icon"/>.</summary>
    public static string Text(string executable, string icon) => $"""
        [Desktop Entry]
        Type=Application
        Name=AVABand
        GenericName=Roguelike Game
        Comment=Angband, the classic roguelike: descend a hundred levels to face Morgoth
        Exec={Quote(executable)}
        TryExec={Escape(executable)}
        Icon={Escape(icon)}
        Terminal=false
        Categories=Game;RolePlaying;
        Keywords=angband;roguelike;rpg;dungeon;tolkien;
        StartupWMClass={WindowClass}

        """.Replace("\r\n", "\n");

    /// <summary>
    /// An Exec argument as the desktop entry spec wants it: in double quotes, with <c>" ` $ \</c> escaped
    /// (and <c>%</c> doubled, since % starts a field code); then, being a string value, every backslash twice.
    /// </summary>
    public static string Quote(string path)
    {
        var s = new StringBuilder("\"");
        foreach (var c in path)
        {
            if (c is '"' or '`' or '$' or '\\') s.Append('\\');
            s.Append(c);
            if (c == '%') s.Append('%');
        }
        return Escape(s.Append('"').ToString());
    }

    /// <summary>A desktop file's string value: a backslash is written twice.</summary>
    private static string Escape(string value) => value.Replace("\\", "\\\\");

    /// <summary>Writes the entry and the icon; gives back what it wrote.</summary>
    public static IReadOnlyList<string> Install(string dataHome, string executable, byte[] iconPng)
    {
        var entry = EntryPath(dataHome);
        var icon = IconPath(dataHome);
        Directory.CreateDirectory(Path.GetDirectoryName(icon)!);
        File.WriteAllBytes(icon, iconPng);
        Directory.CreateDirectory(Path.GetDirectoryName(entry)!);
        File.WriteAllText(entry, Text(executable, icon));
        return [entry, icon];
    }

    /// <summary>Removes the entry and the icon; gives back what was there to remove.</summary>
    public static IReadOnlyList<string> Uninstall(string dataHome)
    {
        var removed = new List<string>();
        foreach (var path in new[] { EntryPath(dataHome), IconPath(dataHome) })
        {
            if (!File.Exists(path)) continue;
            File.Delete(path);
            removed.Add(path);
        }
        return removed;
    }

    /// <summary>
    /// Runs <c>install-desktop</c> or <c>uninstall-desktop</c> for the program running now; the exit code
    /// (0 done, 1 couldn't, 2 not on Linux).
    /// </summary>
    public static int Run(string command, TextWriter output, TextWriter errors)
    {
        if (!OperatingSystem.IsLinux())
        {
            errors.WriteLine($"{command} is for Linux desktops; on Windows and macOS the game has its icon already.");
            return 2;
        }
        var dataHome = DataHome(Environment.GetEnvironmentVariable("XDG_DATA_HOME"),
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
        try
        {
            if (command == UninstallCommand)
            {
                var removed = Uninstall(dataHome);
                output.WriteLine(removed.Count == 0 ? "There was no desktop entry to remove." : "Removed " + string.Join(" and ", removed) + ".");
                return 0;
            }
            if (Environment.ProcessPath is not { } executable)
            {
                errors.WriteLine("Can't tell where this program is, so there's nothing to point the entry at.");
                return 1;
            }
            using var png = typeof(DesktopEntry).Assembly.GetManifestResourceStream("AppIcon.png")!;
            using var bytes = new MemoryStream();
            png.CopyTo(bytes);
            var written = Install(dataHome, executable, bytes.ToArray());
            output.WriteLine($"AVABand is in the app launcher now ({written[0]}), with its icon. If you move the game, run install-desktop again.");
            return 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            errors.WriteLine($"Couldn't {(command == UninstallCommand ? "remove" : "write")} the desktop entry: {ex.Message}");
            return 1;
        }
    }
}
