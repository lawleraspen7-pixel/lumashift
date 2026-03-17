using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Effects;
using NvidiaQuickSwapper.Dialogs;
using NvidiaQuickSwapper.Models;
using NvidiaQuickSwapper.Services;
using NvidiaQuickSwapper.ViewModels;
using Forms = System.Windows.Forms;

namespace NvidiaQuickSwapper;

public partial class MainWindow : Window
{
    private const int HotkeyShowId = 0x1201;
    private const int HotkeyHideId = 0x1202;

    private readonly GammaRampColorService _colorService;
    private readonly MainViewModel _viewModel;
    private readonly Forms.NotifyIcon _notifyIcon;
    private readonly ErrorReporter _errorReporter;
    private HwndSource? _hwndSource;
    private bool _startupUiHandled;

    public MainWindow()
    {
        InitializeComponent();
        WindowAppearanceService.ApplyDarkTitleBar(this);
        _colorService = new GammaRampColorService();
        _viewModel = new MainViewModel(new StorageService(), _colorService, new StartupRegistrationService());
        _errorReporter = new ErrorReporter(AppLogger.Instance);
        DataContext = _viewModel;

        _notifyIcon = new Forms.NotifyIcon
        {
            Icon = LoadTrayIcon(),
            Text = "LumaShift",
            Visible = true
        };
        _notifyIcon.DoubleClick += (_, _) => ShowFromTray();

        Loaded += OnLoaded;
        ContentRendered += OnContentRendered;
        StateChanged += OnStateChanged;
    }

    protected override void OnClosed(EventArgs e)
    {
        UnregisterHotkeys();
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _colorService.Dispose();
        base.OnClosed(e);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _hwndSource = (HwndSource)PresentationSource.FromVisual(this)!;
        _hwndSource.AddHook(WndProc);
        RegisterConfiguredHotkeys();
    }

    private void OnContentRendered(object? sender, EventArgs e)
    {
        HandleStartupPresentation();
    }

    public void HandleStartupPresentation()
    {
        if (_startupUiHandled)
        {
            return;
        }

        _startupUiHandled = true;
        MaybeShowQuickStart();

        if (_viewModel.StartMinimizedToTray)
        {
            HideToTray();
        }
    }

    private void OnStateChanged(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized && _viewModel.MinimizeToTray)
        {
            HideToTray();
        }
    }

    private void SavePresetButton_Click(object sender, RoutedEventArgs e)
    {
        RunSafe(() =>
        {
            var saveDialog = new PresetNameDialog(_viewModel.LoadedPresetName == "Unsaved" ? string.Empty : _viewModel.LoadedPresetName)
            {
                Owner = this
            };

            if (saveDialog.ShowDialog() != true)
            {
                return;
            }

            var presetName = saveDialog.PresetName;
            var overwriteLoadedPreset = _viewModel.HasLoadedPreset &&
                                        string.Equals(presetName, _viewModel.LoadedPresetName, StringComparison.OrdinalIgnoreCase);

            if (overwriteLoadedPreset)
            {
                var overwriteChoice = new ConfirmationDialog(
                    "Overwrite display look",
                    $"Overwrite '{_viewModel.LoadedPresetName}' with the current slider values?",
                    "Overwrite")
                {
                    Owner = this
                };

                if (overwriteChoice.ShowDialog() != true)
                {
                    return;
                }
            }

            var outcome = _viewModel.SavePreset(presetName, overwriteLoadedPreset);
            if (!outcome.Success)
            {
                _errorReporter.ShowOperationFailure(this, "Could not save display look", outcome.Message);
            }
        }, "The display look could not be saved.");
    }

    private async void LoadPresetButton_Click(object sender, RoutedEventArgs e)
    {
        await RunSafeAsync(async () =>
        {
            var presets = _viewModel.GetSavedPresets();
            if (presets.Count == 0)
            {
                return;
            }

            var picker = new PresetManagerDialog(_viewModel, allowLoad: true)
            {
                Owner = this
            };

            if (picker.ShowDialog() != true || picker.SelectedPreset is null)
            {
                return;
            }

            var confirm = new ConfirmationDialog(
                "Apply display look",
                $"Load '{picker.SelectedPreset.Name}' and apply it now?",
                "Apply")
            {
                Owner = this
            };

            if (confirm.ShowDialog() != true)
            {
                return;
            }

            var result = await _viewModel.LoadPresetAsync(picker.SelectedPreset.Id);
            if (!result.Success)
            {
                _errorReporter.ShowOperationFailure(this, "Could not apply display look", result.Message);
            }
        }, "The display look could not be loaded.");
    }

    private async void ApplyCurrentButton_Click(object sender, RoutedEventArgs e)
    {
        await RunSafeAsync(async () =>
        {
            var result = await _viewModel.ApplyCurrentAsync();
            if (!result.Success)
            {
                _errorReporter.ShowOperationFailure(this, "Could not apply current look", result.Message);
            }
        }, "The current look could not be applied.");
    }

    private void SetShowHotkeyButton_Click(object sender, RoutedEventArgs e)
    {
        RunSafe(() =>
        {
            var dialog = new HotkeyCaptureDialog { Owner = this };
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            _viewModel.SetShowHotkey(dialog.Modifiers, dialog.Key);
            RegisterConfiguredHotkeys();
        }, "The show hotkey could not be updated.");
    }

    private void SetHideHotkeyButton_Click(object sender, RoutedEventArgs e)
    {
        RunSafe(() =>
        {
            var dialog = new HotkeyCaptureDialog { Owner = this };
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            _viewModel.SetHideHotkey(dialog.Modifiers, dialog.Key);
            RegisterConfiguredHotkeys();
        }, "The hide hotkey could not be updated.");
    }

    private void ManagePresetsButton_Click(object sender, RoutedEventArgs e)
    {
        RunSafe(() =>
        {
            var dialog = new PresetManagerDialog(_viewModel)
            {
                Owner = this
            };

            dialog.ShowDialog();
        }, "Saved looks could not be opened.");
    }

    private void CompatibilityButton_Click(object sender, RoutedEventArgs e)
    {
        RunSafe(() =>
        {
            var dialog = new CompatibilityDialog
            {
                Owner = this
            };

            dialog.ShowDialog();
        }, "The compatibility notes could not be opened.");
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        RunSafe(() =>
        {
            var dialog = new SettingsDialog(
                _viewModel.GetPreferences(),
                _viewModel.ShowHotkeyText,
                _viewModel.HideHotkeyText)
            {
                Owner = this
            };

            if (ShowWithModalSeparation(dialog) != true)
            {
                return;
            }

            _viewModel.SetPreferences(dialog.Preferences);

            if (dialog.ShowHotkeySelection is { } showHotkey)
            {
                _viewModel.SetShowHotkey(showHotkey.Modifiers, showHotkey.Key);
            }

            if (dialog.HideHotkeySelection is { } hideHotkey)
            {
                _viewModel.SetHideHotkey(hideHotkey.Modifiers, hideHotkey.Key);
            }

            RegisterConfiguredHotkeys();
        }, "Settings could not be saved.");
    }

    private void ResetEditorButton_Click(object sender, RoutedEventArgs e)
    {
        RunSafe(_viewModel.ResetEditorToAppDefaults, "The editor values could not be reset.");
    }

    private async void RestorePreviousButton_Click(object sender, RoutedEventArgs e)
    {
        await RunSafeAsync(async () =>
        {
            var confirm = new ConfirmationDialog(
                "Restore previous look",
                "Restore the display look that was active before the last display look application?",
                "Restore")
            {
                Owner = this
            };

            if (confirm.ShowDialog() != true)
            {
                return;
            }

            var result = await _viewModel.RestorePreviousLookAsync();
            if (!result.Success)
            {
                _errorReporter.ShowOperationFailure(this, "Could not restore previous look", result.Message);
            }
        }, "The previous display look could not be restored.");
    }

    private async void RestoreDefaultButton_Click(object sender, RoutedEventArgs e)
    {
        await RunSafeAsync(async () =>
        {
            var confirm = new ConfirmationDialog(
                "Restore default look",
                "Restore the desktop look that was active when LumaShift first launched?",
                "Restore")
            {
                Owner = this
            };

            if (confirm.ShowDialog() != true)
            {
                return;
            }

            var result = await _viewModel.RestoreDefaultLookAsync();
            if (!result.Success)
            {
                _errorReporter.ShowOperationFailure(this, "Could not restore default look", result.Message);
            }
        }, "The default display look could not be restored.");
    }

    private void RegisterConfiguredHotkeys()
    {
        if (_hwndSource is null)
        {
            return;
        }

        UnregisterHotkeys();

        var show = _viewModel.GetShowHotkey();
        if (show.IsConfigured)
        {
            RegisterOrThrow(_hwndSource.Handle, HotkeyShowId, show, "show");
        }

        var hide = _viewModel.GetHideHotkey();
        if (hide.IsConfigured)
        {
            RegisterOrThrow(_hwndSource.Handle, HotkeyHideId, hide, "hide");
        }
    }

    private void UnregisterHotkeys()
    {
        if (_hwndSource is null)
        {
            return;
        }

        UnregisterHotKey(_hwndSource.Handle, HotkeyShowId);
        UnregisterHotKey(_hwndSource.Handle, HotkeyHideId);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        const int WmHotKey = 0x0312;
        if (msg != WmHotKey)
        {
            return IntPtr.Zero;
        }

        var hotkeyId = wParam.ToInt32();
        var show = _viewModel.GetShowHotkey();
        var hide = _viewModel.GetHideHotkey();
        var isToggle = show.IsConfigured &&
                       hide.IsConfigured &&
                       show.Key == hide.Key &&
                       show.Modifiers == hide.Modifiers;

        if (isToggle)
        {
            ToggleTrayState();
            handled = true;
            return IntPtr.Zero;
        }

        if (hotkeyId == HotkeyShowId)
        {
            ShowFromTray();
            handled = true;
        }
        else if (hotkeyId == HotkeyHideId)
        {
            HideToTray();
            handled = true;
        }

        return IntPtr.Zero;
    }

    private void ToggleTrayState()
    {
        if (IsVisible && WindowState != WindowState.Minimized)
        {
            HideToTray();
            return;
        }

        ShowFromTray();
    }

    private void HideToTray()
    {
        ShowInTaskbar = false;
        WindowState = WindowState.Minimized;
        Hide();
    }

    private void ShowFromTray()
    {
        ShowInTaskbar = true;
        Show();
        WindowState = WindowState.Normal;
        Activate();
        Topmost = true;
        Topmost = false;
        Focus();
    }

    private void MaybeShowQuickStart()
    {
        if (!_viewModel.ShouldShowQuickStart)
        {
            return;
        }

        var dialog = new QuickStartDialog(isOnboardingMode: true)
        {
            Owner = IsVisible ? this : null
        };

        dialog.ShowDialog();
        if (dialog.DontShowAgain)
        {
            _viewModel.MarkQuickStartReviewed();
        }
    }

    private bool? ShowWithModalSeparation(Window dialog)
    {
        var originalOpacity = Opacity;
        var originalEffect = Effect;

        try
        {
            Opacity = 0.5;
            Effect = new BlurEffect
            {
                Radius = 12,
                RenderingBias = RenderingBias.Performance
            };

            return dialog.ShowDialog();
        }
        finally
        {
            Effect = originalEffect;
            Opacity = originalOpacity;
        }
    }

    private static Icon LoadTrayIcon()
    {
        var pngPath = Path.Combine(AppContext.BaseDirectory, "Assets", "LumaShiftMark.png");
        if (!File.Exists(pngPath))
        {
            return SystemIcons.Application;
        }

        using var sourceBitmap = new Bitmap(pngPath);
        using var resizedBitmap = new Bitmap(sourceBitmap, 32, 32);
        var iconHandle = resizedBitmap.GetHicon();
        try
        {
            using var icon = System.Drawing.Icon.FromHandle(iconHandle);
            return (System.Drawing.Icon)icon.Clone();
        }
        finally
        {
            DestroyIcon(iconHandle);
        }
    }

    private void RegisterOrThrow(IntPtr windowHandle, int hotkeyId, HotkeyBinding binding, string label)
    {
        if (RegisterHotKey(windowHandle, hotkeyId, (uint)binding.Modifiers, (uint)binding.Key))
        {
            return;
        }

        throw new InvalidOperationException($"Windows could not register the {label} hotkey. Try a different key combination.");
    }

    private void RunSafe(Action action, string fallbackMessage)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            _errorReporter.ShowOperationFailure(this, "Action failed", fallbackMessage, ex);
        }
    }

    private async Task RunSafeAsync(Func<Task> action, string fallbackMessage)
    {
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            _errorReporter.ShowOperationFailure(this, "Action failed", fallbackMessage, ex);
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);
}
