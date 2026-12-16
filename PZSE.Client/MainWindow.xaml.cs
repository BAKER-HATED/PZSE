using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using PZSE.Client.ViewModels;

namespace PZSE.Client;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm = new();
    private readonly DispatcherTimer _toastTimer;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _vm;

        _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        _toastTimer.Tick += (_, _) =>
        {
            _toastTimer.Stop();
            _vm.ClearToast();
        };

        _vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.ToastMessage) && _vm.HasToast)
            {
                _toastTimer.Stop();
                _toastTimer.Start();
            }
        };

        _vm.RawBlobUpdated += () =>
        {
            TraceView.SetTrace(_vm.CurrentTrace);
            HexView.SetBytes(_vm.CurrentRawBytes, _vm.HighlightOffsets);
        };

        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && Keyboard.FocusedElement is TextBox tb)
            {
                tb.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
            }
        };
    }

    private void BtnOpenFile_Click(object sender, RoutedEventArgs e)
    {
        string zomboidSaves = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Zomboid",
            "Saves");

        var ofd = new OpenFileDialog
        {
            Title = "Open Project Zomboid players.db",
            Filter = "Project Zomboid Save DB (*.db;*.sqlite)|*.db;*.sqlite|All files (*.*)|*.*",
            InitialDirectory = Directory.Exists(zomboidSaves)
                ? zomboidSaves
                : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
        };

        if (ofd.ShowDialog(this) == true)
        {
            _vm.OpenFile(ofd.FileName);
        }
    }

    private void BtnExport_Click(object sender, RoutedEventArgs e)
    {
        var sfd = new SaveFileDialog
        {
            Title = "Export players.db (back up the original first)",
            Filter = "SQLite Database (*.db)|*.db|All files (*.*)|*.*",
            FileName = "players.db",
            OverwritePrompt = true
        };

        if (sfd.ShowDialog(this) != true) return;

        try
        {
            _vm.ExportToFile(sfd.FileName);
        }
        catch (Exception ex)
        {
            _vm.ShowToast($"Export failed: {ex.Message}", isError: true);
        }
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.ModifiedCount > 0 &&
            MessageBox.Show(
                this,
                "Discard unsaved changes and close the database?",
                "Unsaved changes",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            return;
        }

        _vm.CloseDatabase();
    }

    private void BtnResetAll_Click(object sender, RoutedEventArgs e) => _vm.ResetAllPlayers();
    private void BtnResetPlayer_Click(object sender, RoutedEventArgs e) => _vm.ResetCurrentPlayer();
    private void BtnRevive_Click(object sender, RoutedEventArgs e) => _vm.ReviveCurrentPlayer();
    private void BtnRestoreHealth_Click(object sender, RoutedEventArgs e) => _vm.RestoreFullHealthCurrentPlayer();

    private void BtnRemoveTrait_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string trait })
        {
            _vm.RemoveTrait(trait);
        }
    }

    private void Window_DragEnter(object sender, DragEventArgs e) => UpdateDropState(e, isOver: true);
    private void Window_DragOver(object sender, DragEventArgs e) => UpdateDropState(e, isOver: true);

    private void Window_DragLeave(object sender, DragEventArgs e)
    {
        SetDropZoneHighlight(false);
    }

    private void Window_Drop(object sender, DragEventArgs e)
    {
        SetDropZoneHighlight(false);
        if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;

        if (e.Data.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
        {
            if (_vm.IsOpen && _vm.ModifiedCount > 0 &&
                MessageBox.Show(
                    this,
                    "Discard unsaved changes and open the dropped file?",
                    "Unsaved changes",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning) != MessageBoxResult.Yes)
            {
                return;
            }

            _vm.OpenFile(files[0]);
        }
    }

    private void UpdateDropState(DragEventArgs e, bool isOver)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            e.Effects = DragDropEffects.Copy;
            SetDropZoneHighlight(isOver);
        }
        else
        {
            e.Effects = DragDropEffects.None;
        }
        e.Handled = true;
    }

    private void SetDropZoneHighlight(bool active)
    {
        if (DropZoneBorder is null) return;
        DropZoneBorder.BorderBrush = active
            ? (Brush)FindResource("AccentBrush")
            : (Brush)FindResource("LineBrush");
        DropZoneBorder.Background = active
            ? (Brush)FindResource("AccentSoftBrush")
            : (Brush)FindResource("BgRaisedBrush");
    }

    private void Window_Closing(object sender, CancelEventArgs e)
    {
        if (_vm.ModifiedCount > 0 &&
            MessageBox.Show(
                this,
                "You have unsaved changes. Close anyway?",
                "Unsaved changes",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            e.Cancel = true;
            return;
        }

        _toastTimer.Stop();
        _vm.Dispose();
    }
}
