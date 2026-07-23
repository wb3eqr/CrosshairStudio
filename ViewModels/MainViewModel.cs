using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using CrosshairStudio.Models;

namespace CrosshairStudio.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    private CrosshairPreset? _selectedPreset;
    private double _previewScale = 3;
    private bool _isOverlayVisible;
    private string _previewBg = "dark";
    private string _hotkeyText = "F2";

    public ObservableCollection<CrosshairPreset> Presets { get; } = new();
    private int _presetCounter;
    public ICommand AddPresetCommand { get; }
    public ICommand DeletePresetCommand { get; }
    public ICommand DuplicatePresetCommand { get; }
    public ICommand ResetToDefaultsCommand { get; }
    public ICommand CloseWindowCommand { get; }
    public ICommand MinimizeWindowCommand { get; }
    public ICommand MaximizeWindowCommand { get; }
    public ICommand ToggleOverlayCommand { get; }
    public ICommand ExportPresetsCommand { get; }
    public ICommand ImportPresetsCommand { get; }

    public CrosshairPreset? SelectedPreset
    {
        get => _selectedPreset;
        set { _selectedPreset = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsPresetSelected)); }
    }

    public bool IsPresetSelected => SelectedPreset != null;

    public bool IsOverlayVisible
    {
        get => _isOverlayVisible;
        set { _isOverlayVisible = value; OnPropertyChanged(); }
    }

    public double PreviewScale
    {
        get => _previewScale;
        set { _previewScale = value; OnPropertyChanged(); }
    }

    public string PreviewBg
    {
        get => _previewBg;
        set { _previewBg = value; OnPropertyChanged(); OnPropertyChanged(nameof(PreviewBgBrush)); }
    }

    public System.Windows.Media.Brush PreviewBgBrush => PreviewBg switch
    {
        "light" => new SolidColorBrush(System.Windows.Media.Color.FromRgb(0xE8, 0xE8, 0xE8)),
        "grid" => new DrawingBrush
        {
            TileMode = TileMode.Tile,
            Viewport = new Rect(0, 0, 16, 16),
            ViewportUnits = BrushMappingMode.Absolute,
            Drawing = new DrawingGroup
            {
                Children = new DrawingCollection
                {
                    new GeometryDrawing { Brush = System.Windows.Media.Brushes.White, Geometry = new RectangleGeometry(new Rect(0, 0, 16, 16)) },
                    new GeometryDrawing { Brush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0xCC, 0xCC, 0xCC)), Geometry = new RectangleGeometry(new Rect(0, 0, 8, 8)) },
                    new GeometryDrawing { Brush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0xCC, 0xCC, 0xCC)), Geometry = new RectangleGeometry(new Rect(8, 8, 8, 8)) }
                }
            }
        },
        _ => new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x1A, 0x1A, 0x1A))
    };

    public string HotkeyText
    {
        get => _hotkeyText;
        set { _hotkeyText = value; OnPropertyChanged(); }
    }

    public MainViewModel()
    {
        foreach (var preset in CrosshairPreset.GetDefaults())
            Presets.Add(preset);

        if (Presets.Count > 0)
            SelectedPreset = Presets[0];

        AddPresetCommand = new RelayCommand(_ =>
        {
            _presetCounter++;
            var preset = new CrosshairPreset { Name = $"Новый пресет {_presetCounter}", Color = Colors.Lime };
            Presets.Add(preset);
            SelectedPreset = preset;
        });

        DeletePresetCommand = new RelayCommand(_ =>
        {
            if (SelectedPreset == null) return;
            Presets.Remove(SelectedPreset);
            SelectedPreset = Presets.Count > 0 ? Presets[^1] : null;
        }, _ => SelectedPreset != null);

        DuplicatePresetCommand = new RelayCommand(_ =>
        {
            if (SelectedPreset == null) return;
            var clone = SelectedPreset.Clone();
            Presets.Insert(Presets.IndexOf(SelectedPreset) + 1, clone);
            SelectedPreset = clone;
        }, _ => SelectedPreset != null);

        ResetToDefaultsCommand = new RelayCommand(_ =>
        {
            Presets.Clear();
            foreach (var preset in CrosshairPreset.GetDefaults())
                Presets.Add(preset);
            SelectedPreset = Presets.Count > 0 ? Presets[0] : null;
        });

        ToggleOverlayCommand = new RelayCommand(_ =>
        {
            IsOverlayVisible = !IsOverlayVisible;
        });

        ExportPresetsCommand = new RelayCommand(_ =>
        {
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "JSON файл|*.json",
                DefaultExt = ".json",
                FileName = "crosshair-presets.json"
            };
            if (dialog.ShowDialog() == true)
            {
                var json = System.Text.Json.JsonSerializer.Serialize(Presets.ToList(), new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(dialog.FileName, json);
            }
        });

        ImportPresetsCommand = new RelayCommand(_ =>
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "JSON файл|*.json",
                DefaultExt = ".json"
            };
            if (dialog.ShowDialog() == true)
            {
                var json = File.ReadAllText(dialog.FileName);
                var list = System.Text.Json.JsonSerializer.Deserialize<List<CrosshairPreset>>(json);
                if (list != null)
                {
                    Presets.Clear();
                    foreach (var p in list) Presets.Add(p);
                    SelectedPreset = Presets.Count > 0 ? Presets[0] : null;
                }
            }
        });

        CloseWindowCommand = new RelayCommand(_ =>
        {
            foreach (Window w in System.Windows.Application.Current.Windows)
                if (w.DataContext == this) w.Close();
        });

        MinimizeWindowCommand = new RelayCommand(_ =>
        {
            foreach (Window w in System.Windows.Application.Current.Windows)
                if (w.DataContext == this) w.WindowState = WindowState.Minimized;
        });

        MaximizeWindowCommand = new RelayCommand(_ =>
        {
            foreach (Window w in System.Windows.Application.Current.Windows)
                if (w.DataContext == this)
                    w.WindowState = w.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        });
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public class RelayCommand : ICommand
{
    private readonly Action<object?> _execute;
    private readonly Func<object?, bool>? _canExecute;

    public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) => _canExecute?.Invoke(parameter) ?? true;
    public void Execute(object? parameter) => _execute(parameter);
}