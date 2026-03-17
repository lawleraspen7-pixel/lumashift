using System.Windows;
using Microsoft.Win32;
using NvidiaQuickSwapper.Models;
using NvidiaQuickSwapper.Services;
using NvidiaQuickSwapper.ViewModels;
using OpenFileDialog = Microsoft.Win32.OpenFileDialog;
using SaveFileDialog = Microsoft.Win32.SaveFileDialog;

namespace NvidiaQuickSwapper.Dialogs;

public partial class PresetManagerDialog : Window
{
    private readonly MainViewModel _viewModel;
    private readonly ErrorReporter _errorReporter;

    public PresetManagerDialog(MainViewModel viewModel)
    {
        InitializeComponent();
        WindowAppearanceService.ApplyDarkTitleBar(this);
        _viewModel = viewModel;
        _errorReporter = new ErrorReporter(AppLogger.Instance);
        PresetListBox.ItemsSource = _viewModel.SavedPresets;
        PresetListBox.SelectedIndex = 0;
    }

    private NvidiaPreset? SelectedPreset => PresetListBox.SelectedItem as NvidiaPreset;

    private void RenameButton_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedPreset is null)
        {
            return;
        }

        var dialog = new PresetNameDialog(SelectedPreset.Name) { Owner = this };
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        var outcome = _viewModel.RenamePreset(SelectedPreset.Id, dialog.PresetName);
        if (!outcome.Success)
        {
            _errorReporter.ShowOperationFailure(this, "Could not rename display look", outcome.Message);
        }

        RefreshList();
    }

    private void DuplicateButton_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedPreset is null)
        {
            return;
        }

        var outcome = _viewModel.DuplicatePreset(SelectedPreset.Id);
        if (!outcome.Success)
        {
            _errorReporter.ShowOperationFailure(this, "Could not duplicate display look", outcome.Message);
        }

        RefreshList();
    }

    private void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedPreset is null)
        {
            return;
        }

        var confirm = new ConfirmationDialog("Delete display look", $"Delete '{SelectedPreset.Name}'?", "Delete")
        {
            Owner = this
        };

        if (confirm.ShowDialog() != true)
        {
            return;
        }

        var outcome = _viewModel.DeletePreset(SelectedPreset.Id);
        if (!outcome.Success)
        {
            _errorReporter.ShowOperationFailure(this, "Could not delete display look", outcome.Message);
        }

        RefreshList();
    }

    private void ExportButton_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedPreset is null)
        {
            return;
        }

        var dialog = new SaveFileDialog
        {
            Filter = "Display look files (*.nqs.json)|*.nqs.json|JSON files (*.json)|*.json",
            FileName = $"{SelectedPreset.Name}.nqs.json"
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        var outcome = _viewModel.ExportPreset(SelectedPreset.Id, dialog.FileName);
        if (!outcome.Success)
        {
            _errorReporter.ShowOperationFailure(this, "Could not export display look", outcome.Message);
        }
    }

    private void ImportButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Display look files (*.nqs.json;*.json)|*.nqs.json;*.json|All files (*.*)|*.*"
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        var outcome = _viewModel.ImportPreset(dialog.FileName);
        if (!outcome.Success)
        {
            _errorReporter.ShowOperationFailure(this, "Could not import display look", outcome.Message);
        }

        RefreshList();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }

    private void RefreshList()
    {
        var selectedId = SelectedPreset?.Id;

        if (selectedId is null)
        {
            PresetListBox.SelectedIndex = 0;
            return;
        }

        var match = _viewModel.SavedPresets.FirstOrDefault(p => p.Id == selectedId.Value);
        PresetListBox.SelectedItem = match ?? _viewModel.SavedPresets.FirstOrDefault();
    }
}
