using Angband.Avalonia.ViewModels;
using Angband.Avalonia.Views;
using Angband.Core.Game;
using System.Diagnostics;
using Angband.Audio;
using Angband.Input;
using Angband.Avalonia.Input;
using Avalonia.Threading;
using Angband.Data;
using Angband.Data.Tiles;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace Angband.Avalonia;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var settings = AppSettings.Load();
            // The game's data with the user's mods (Settings → Mods): those switched off are skipped, and a
            // mod that breaks the data is left out (its errors shown on the Mods tab) rather than stopping the game.
            var data = DataLoader.LoadDefault(settings.DisabledMods, out var mods);
            var problems = new List<string>();
            foreach (var mod in mods.Where(m => m.State == ModLoadState.Failed))
                problems.Add($"Mod '{mod.Name}' was not loaded: {mod.Error}");
            var tilesets = TilesetCatalog.DiscoverDefault(problems);
            var vm = new MainWindowViewModel(data, tilesets, settings, s => s.Save());
            vm.UseMods(DataLoader.UserModsRoot, mods);

            // Audio is optional: without a device (or with --no-audio) the game is simply silent.
            var engine = desktop.Args?.Contains("--no-audio") == true ? new NullAudioEngine() : OpenAlAudioEngine.CreateOrSilent(AudioBuffer.PeriodFrames(settings.AudioBuffer, VirtualMachine.Detect()));
            var director = new SoundDirector(engine);
            vm.UseAudio(new AudioServices(engine, director, SoundPackCatalog.DiscoverDefault(problems)));
            desktop.Exit += (_, _) => { director.Dispose(); engine.Dispose(); };

            // Input: saved key/button bindings; gamepads via SDL (optional; --no-gamepad disables).
            var bindings = InputBindings.Load();
            var pad = desktop.Args?.Contains("--no-gamepad") == true ? null : SdlGamepadProvider.TryCreate(bindings);
            var gamepad = pad is null ? null : new GamepadService(pad);
            vm.UseInput(bindings, gamepad, b => b.Save());
            if (pad is not null)
            {
                var timer = new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Input, (_, _) =>
                {
                    pad.Poll();
                    vm.RefreshGamepadStatus();
                });
                timer.Start();
                desktop.Exit += (_, _) => { timer.Stop(); pad.Dispose(); };
            }
            // Saved characters: continue the most recent living one (unless a seed was asked for).
            vm.UseRecords(RecordStore.Default());
            vm.UseSaves(SaveStore.Default(), resume: !(desktop.Args ?? []).Contains("--seed"));
            vm.UseStrongroom(StrongroomStore.Default()); // (Butterbur's lockers, shared by all your characters; after the saves, to check them)
            foreach (var problem in problems) Trace.WriteLine(problem);
            ApplyDebugArguments(vm, desktop.Args ?? []);
            var args = desktop.Args ?? [];
            var mainWindow = new MainWindow
            {
                DataContext = vm,
                ShowTitleAtStart = !args.Contains("--seed") && !args.Contains("--depth") && !args.Contains("--no-title"),
            };
            // Through the window, so the B button can close dialogs and the game ignores the pad behind them.
            if (pad is not null) pad.ActionTriggered += mainWindow.HandleGamepadAction;
            // A button let go: holding the wheel's button, pointing and letting go chooses.
            if (pad is not null) pad.Mapper.ActionReleased += mainWindow.HandleGamepadRelease;
            // The right stick aims a reticle at monsters, or looks around the map; let go and the view comes back.
            if (pad is not null)
            {
                pad.Mapper.RightStickPushed += mainWindow.HandleRightStick;
                pad.Mapper.RightStickReleased += vm.RightStickReleased;
            }
            // Full screen from the start, unless turned off (F11) last time.
            if (vm.IsFullScreen) mainWindow.ApplyFullScreen(true);
            desktop.MainWindow = mainWindow;
        }
        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>Supports <c>--seed N</c> and <c>--depth N</c> for reproducing a game or level.</summary>
    private static void ApplyDebugArguments(MainWindowViewModel vm, string[] args)
    {
        string? Value(string name)
        {
            var i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        if (ulong.TryParse(Value("--seed"), out var seed)) vm.StartGame(seed);
        if (int.TryParse(Value("--depth"), out var depth)) vm.Execute(new DebugJumpCommand(depth));
    }
}
