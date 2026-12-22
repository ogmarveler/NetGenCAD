using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using Avalonia.Threading;
using NetGenCAD.Core.Material;
using NetGenCAD.Core.Primitives;
using NetGenCAD.Designer.Repositories;
using NetGenCAD.UI.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using static NetGenCAD.Core.Measurements.Colors;
using static NetGenCAD.Core.Measurements.Selector;
using Markdown.Avalonia;
using System.IO;

namespace NetGenCAD.UI.Views;

public partial class ScadObjectView : UserControl, INotifyPropertyChanged
{
    private ScadObjectViewModel ViewModel => (ScadObjectViewModel)DataContext!;
    private Window? _parentWindow;
    private IDisposable? _clientSizeObserver;
    private readonly HashSet<DataGrid> _pendingSolidColumnOrdering = new();

    // Adjust based on your needs:
    // - 1200: Wraps earlier for smaller screens
    // - 1400: Current setting (good for most laptops)
    // - 1600: Only wraps for tablet/small screens
    private const double WRAP_THRESHOLD_WIDTH = 2560;

    public ScadObjectView()
    {
        InitializeComponent();
        DataContext = App.Services!.GetRequiredService<ScadObjectViewModel>();

        // Wait for the control to be attached to the visual tree to access the parent window
        this.AttachedToVisualTree += ScadObjectView_AttachedToVisualTree;
        // Add columns after the control is attached (application is initialized)
        foreach (var solidGrid in new[] { SolidDataGrid, SolidDataGridImperial })
        {
            solidGrid.Columns.Add(DataGridButtonColumns.Delete<SolidDimensions>(s => ViewModel.DeleteSelectedItemAsync(s), tag: 0));
            solidGrid.Columns.Add(DataGridButtonColumns.View<SolidDimensions>(s => ViewModel.ShowOSCADSolidMethod(s), tag: 1));
        }
        ModulesDataGrid.Columns.Add(DataGridButtonColumns.Delete<ModuleDimensions>(m => ViewModel.DeleteSelectedItemAsync(m)));
        ModulesDataGrid.Columns.Add(DataGridButtonColumns.View<ModuleDimensions>(m => ViewModel.ShowOSCADModuleMethod(m)));
        AddSolidCountColumnsToModuleDataGrid();
    }

    // Header, matching solid types (empty = every solid) for each module count column
    private static readonly (string Header, string[] SolidTypes)[] ModuleCountColumns =
    [
        ("Ball", ["Sphere"]),
        ("Cube", ["Round Cube", "Cube"]),
        ("Cyli", ["Round Cylinder", "Cylinder"]),
        ("Poly", ["Polyhedron"]),
        ("Surf", ["Surface"]),
        ("Text", ["Text"]),
        ("All", [])
    ];

    private static TextBlock CreateCenteredText(string text) => new()
    {
        Text = text,
        HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
        VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
        Margin = new Avalonia.Thickness(0),
        Padding = new Avalonia.Thickness(0),
        FontSize = 12
    };

    private void AddSolidCountColumnsToModuleDataGrid()
    {
        var displayIndex = 5;
        foreach (var (header, solidTypes) in ModuleCountColumns)
        {
            ModulesDataGrid.Columns.Add(new DataGridTemplateColumn
            {
                HeaderTemplate = new FuncDataTemplate<object>((_, _) => CreateCenteredText(header)),
                CellTemplate = new FuncDataTemplate<object>((item, _) => CreateCenteredText(
                    (item is ModuleDimensions module
                        ? ViewModel.SolidDimensions.Count(s => s.ModuleDimensionsId == module.Id && (solidTypes.Length == 0 || solidTypes.Contains(s.SolidType)))
                        : 0).ToString())),
                CanUserSort = false,
                DisplayIndex = displayIndex++
            });
        }
    }

    private void ScadObjectView_AttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        // Get the parent window
        _parentWindow = this.FindAncestorOfType<Window>();

        if (_parentWindow != null)
        {
            // Subscribe to ClientSize changes using Avalonia's property system
            _clientSizeObserver = _parentWindow.GetObservable(Window.ClientSizeProperty)
                .Subscribe(size =>
                {
                    AdjustLayoutBasedOnWindowWidth(size.Width);
                    SetDataGridMaxHeight(size.Height * 0.93);
                });

            // Set initial layout based on current window width
            AdjustLayoutBasedOnWindowWidth(_parentWindow.ClientSize.Width);
        }
    }

    private void SetDataGridMaxHeight(double maxHeight)
    {
        SolidDataGrid.MaxHeight = maxHeight;
        SolidDataGridImperial.MaxHeight = maxHeight;
        // Modules grid is 62% of the solid grids
        ModulesDataGrid.MaxHeight = maxHeight * 0.62;
    }

    // Minimum window width (DIPs) at which an optional column is shown. Columns not listed are always shown
    // (SolidType, Layer, OperationType, Length, Width, Height must stay unlisted).
    private static double GetColumnMinWidth(string propertyName) => propertyName switch
    {
        "Thickness_MM" or "Thickness_IN" => 1300,
        "Radius_MM" or "Radius_IN" => 1300,
        "Radius1_MM" or "Radius1_IN" => 1300,
        "Radius2_MM" or "Radius2_IN" => 1300,
        "CylinderHeight_MM" or "CylinderHeight_IN" => 1300,
        "Description" => 1500,
        "XRotate" or "YRotate" or "ZRotate" => 1600,
        "XOffset_MM" or "YOffset_MM" or "ZOffset_MM" => 1700,
        "XOffset_IN" or "YOffset_IN" or "ZOffset_IN" => 1700,
        "ModuleColor" => 1800,
        _ => 0
    };

    private readonly Dictionary<DataGridColumn, double> _columnMinWidths = new();
    private double _lastWindowWidth;

    private void ApplyColumnVisibility(double windowWidth)
    {
        if (windowWidth <= 0)
            return;

        _lastWindowWidth = windowWidth;
        foreach (var (column, minWidth) in _columnMinWidths)
        {
            var visible = windowWidth >= minWidth;
            if (column.IsVisible != visible)
                column.IsVisible = visible;
        }
    }

    private void AdjustLayoutBasedOnWindowWidth(double windowWidth)
    {
        ApplyColumnVisibility(windowWidth);

        if (windowWidth < WRAP_THRESHOLD_WIDTH)
        {
            // Switch to vertical stacking when width is too small
            AdjustLayoutForNarrowScreen();
        }
        else
        {
            // Use side-by-side layout for wider screens
            AdjustLayoutForWideScreen();
        }
    }

    // Columns hidden in both unit views, and the per-unit columns (suffix _MM or _IN) with their header labels
    private static readonly string[] CommonExcludedSolidColumns =
    [
        "Id", "ModuleDimensionsId", "OpenSCAD_DecimalPlaces", "CreatedAt", "Resolution", "OSCADMethod", "AxisDimensionsId", "AxisOSCADMethod",
        "Round_r_MM", "Round_r_IN", "Round_h_MM", "Round_h_IN", "ModuleName", "Material", "Name", "Volume_IN3", "Volume_CM3",
        "SurfaceInvert", "SurfaceCenter", "SurfaceFilePath", "Alpha", "ScaleX", "ScaleY", "ScaleZ", "FontStyle", "ModuleFile", "ObjectDimensionsId"
    ];

    private static readonly (string Name, string Label)[] UnitSolidColumns =
    [
        ("Length", "L"), ("Width", "W"), ("Height", "H"), ("Thickness", "T"), ("Radius", "R"), ("Radius1", "R1"), ("Radius2", "R2"),
        ("CylinderHeight", "Cyl H"), ("XOffset", "X"), ("YOffset", "Y"), ("ZOffset", "Z")
    ];

    private static readonly HashSet<string> MetricExcludedSolidColumns = BuildExcludedSolidColumns("_IN");
    private static readonly HashSet<string> ImperialExcludedSolidColumns = BuildExcludedSolidColumns("_MM");
    private static readonly Dictionary<string, string> MetricSolidHeaders = BuildSolidHeaders("_MM", "mm");
    private static readonly Dictionary<string, string> ImperialSolidHeaders = BuildSolidHeaders("_IN", "in");

    private static HashSet<string> BuildExcludedSolidColumns(string hiddenUnitSuffix)
    {
        var excluded = new HashSet<string>(CommonExcludedSolidColumns);
        foreach (var (name, _) in UnitSolidColumns)
            excluded.Add(name + hiddenUnitSuffix);
        return excluded;
    }

    private static Dictionary<string, string> BuildSolidHeaders(string unitSuffix, string unit)
    {
        var headers = new Dictionary<string, string>
        {
            { "SolidType", "Solid Type" },
            { "XRotate", "X°" },
            { "YRotate", "Y°" },
            { "ZRotate", "Z°" },
            { "OperationType", "Apply To" },
            { "Description", "Description" },
            { "ModuleColor", "Color" },
            { "Layer", "L" },
            { "TextVAlign", "V Align" },
            { "TextHAlign", "H Align" },
            { "TextContent", "Content" },
            { "TextSize", "Size" },
            { "ShapeName", "Poly Shape" },
            { "LanguageInput", "Lang" },
            { "TextDirection", "Dir" }
        };
        foreach (var (name, label) in UnitSolidColumns)
            headers[name + unitSuffix] = $"{label} ({unit})";
        return headers;
    }

    private void DataGrid_AutoGeneratingColumnObject(object? sender, DataGridAutoGeneratingColumnEventArgs e) =>
        ApplySolidColumn(SolidDataGrid, MetricExcludedSolidColumns, MetricSolidHeaders, e);

    private void DataGrid_AutoGeneratingColumnObjectImperial(object? sender, DataGridAutoGeneratingColumnEventArgs e) =>
        ApplySolidColumn(SolidDataGridImperial, ImperialExcludedSolidColumns, ImperialSolidHeaders, e);

    private void ApplySolidColumn(DataGrid grid, HashSet<string> excludedColumns, Dictionary<string, string> columnHeaders, DataGridAutoGeneratingColumnEventArgs e)
    {
        NumericDataGridTextColumn.Apply(e);

        if (excludedColumns.Contains(e.PropertyName) || ShouldExcludePropertyWithAllZeros(e.PropertyName))
        {
            e.Cancel = true;
            return;
        }

        if (columnHeaders.TryGetValue(e.PropertyName, out var header))
            e.Column.Header = header;

        if (e.Column is DataGridTextColumn textColumn)
            textColumn.FontSize = 12;

        ConfigureSolidColumnOrder(grid, e);
    }

    private void ConfigureSolidColumnOrder(DataGrid grid, DataGridAutoGeneratingColumnEventArgs e)
    {
        e.Column.Tag = e.PropertyName switch
        {
            "SolidType" => 2,
            "Layer" => 3,
            "OperationType" => 4,
            "Description" => 5,
            "ModuleColor" => 6,
            "XOffset_MM" or "XOffset_IN" => 7,
            "YOffset_MM" or "YOffset_IN" => 8,
            "ZOffset_MM" or "ZOffset_IN" => 9,
            "Length_MM" or "Length_IN" => 10,
            "Width_MM" or "Width_IN" => 11,
            "Height_MM" or "Height_IN" => 12,
            "Thickness_MM" or "Thickness_IN" => 13,
            "Radius_MM" or "Radius_IN" => 14,
            "Radius1_MM" or "Radius1_IN" => 15,
            "Radius2_MM" or "Radius2_IN" => 16,
            "CylinderHeight_MM" or "CylinderHeight_IN" => 17,
            "XRotate" => 18,
            "YRotate" => 19,
            "ZRotate" => 20,
            _ => 21
        };

        var minWidth = GetColumnMinWidth(e.PropertyName);
        if (minWidth > 0)
        {
            _columnMinWidths[e.Column] = minWidth;
            e.Column.IsVisible = _lastWindowWidth <= 0 || _lastWindowWidth >= minWidth;
        }

        if (e.PropertyName is "Layer" or "OperationType")
            e.Column.Sort();
        else if (e.PropertyName == "SolidType" && e.Column is DataGridTextColumn solidTypeColumn)
            solidTypeColumn.FontWeight = FontWeight.SemiBold;

        // Column insertion can shift display indices, so order after generation completes.
        if (_pendingSolidColumnOrdering.Add(grid))
        {
            Dispatcher.UIThread.Post(() =>
            {
                _pendingSolidColumnOrdering.Remove(grid);
                var columns = grid.Columns
                    .OrderBy(column => column.Tag is int order ? order : column.DisplayIndex)
                    .ToArray();
                for (int i = 0; i < columns.Length; i++)
                    columns[i].DisplayIndex = i;

                ApplyColumnVisibility(_lastWindowWidth);
            });
        }
    }

    /// <summary>
    /// AOT-safe method to check if a property should be excluded because all values are 0.
    /// Uses explicit property checks instead of reflection.
    /// </summary>
    private bool ShouldExcludePropertyWithAllZeros(string propertyName)
    {
        if (ViewModel?.SolidDimensions == null || !ViewModel.SolidDimensions.Any())
            return false;

        // Use switch expression with explicit property access (AOT-safe)
        return propertyName switch
        {
            // Rotation properties
            "XRotate" => ViewModel.SolidDimensions.All(s => Math.Abs(s.XRotate) == 0.0),
            "YRotate" => ViewModel.SolidDimensions.All(s => Math.Abs(s.YRotate) == 0.0),
            "ZRotate" => ViewModel.SolidDimensions.All(s => Math.Abs(s.ZRotate) == 0.0),

            // Offset properties (Metric)
            "XOffset_MM" => ViewModel.SolidDimensions.All(s => Math.Abs(s.XOffset_MM) == 0.0),
            "YOffset_MM" => ViewModel.SolidDimensions.All(s => Math.Abs(s.YOffset_MM) == 0.0),
            "ZOffset_MM" => ViewModel.SolidDimensions.All(s => Math.Abs(s.ZOffset_MM) == 0.0),

            // Offset properties (Imperial)
            "XOffset_IN" => ViewModel.SolidDimensions.All(s => Math.Abs(s.XOffset_IN) == 0.0),
            "YOffset_IN" => ViewModel.SolidDimensions.All(s => Math.Abs(s.YOffset_IN) == 0.0),
            "ZOffset_IN" => ViewModel.SolidDimensions.All(s => Math.Abs(s.ZOffset_IN) == 0.0),

            // Thickness
            "Thickness_MM" => ViewModel.SolidDimensions.All(s => Math.Abs(s.Thickness_MM) == 0.0),
            "Thickness_IN" => ViewModel.SolidDimensions.All(s => Math.Abs(s.Thickness_IN) == 0.0),

            // Optional radius properties
            "Radius_MM" => ViewModel.SolidDimensions.All(s => Math.Abs(s.Radius_MM) == 0.0),
            "Radius_IN" => ViewModel.SolidDimensions.All(s => Math.Abs(s.Radius_IN) == 0.0),
            "Radius1_MM" => ViewModel.SolidDimensions.All(s => Math.Abs(s.Radius1_MM) == 0.0),
            "Radius1_IN" => ViewModel.SolidDimensions.All(s => Math.Abs(s.Radius1_IN) == 0.0),
            "Radius2_MM" => ViewModel.SolidDimensions.All(s => Math.Abs(s.Radius2_MM) == 0.0),
            "Radius2_IN" => ViewModel.SolidDimensions.All(s => Math.Abs(s.Radius2_IN) == 0.0),

            // Cylinder Height
            "CylinderHeight_MM" => ViewModel.SolidDimensions.All(s => Math.Abs(s.CylinderHeight_MM) == 0.0),
            "CylinderHeight_IN" => ViewModel.SolidDimensions.All(s => Math.Abs(s.CylinderHeight_IN) == 0.0),

            // Rounding properties
            "Round_r_MM" => ViewModel.SolidDimensions.All(s => Math.Abs(s.Round_r_MM) == 0.0),
            "Round_h_MM" => ViewModel.SolidDimensions.All(s => Math.Abs(s.Round_h_MM) == 0.0),
            "Round_r_IN" => ViewModel.SolidDimensions.All(s => Math.Abs(s.Round_r_IN) == 0.0),
            "Round_h_IN" => ViewModel.SolidDimensions.All(s => Math.Abs(s.Round_h_IN) == 0.0),

            // Text properties
            "FontStyle" => ViewModel.SolidDimensions.All(s => string.IsNullOrWhiteSpace(s.FontStyle)),
            "TextVAlign" => ViewModel.SolidDimensions.All(s => string.IsNullOrWhiteSpace(s.TextVAlign)),
            "TextHAlign" => ViewModel.SolidDimensions.All(s => string.IsNullOrWhiteSpace(s.TextHAlign)),
            "TextDirection" => ViewModel.SolidDimensions.All(s => string.IsNullOrWhiteSpace(s.TextDirection)),
            "TextContent" => ViewModel.SolidDimensions.All(s => string.IsNullOrWhiteSpace(s.TextContent)),
            "TextSize" => ViewModel.SolidDimensions.All(s => Math.Abs(s.TextSize) == 0.0),
            "LanguageInput" => ViewModel.SolidDimensions.All(s => string.IsNullOrWhiteSpace(s.LanguageInput)),
            // Polyhedron Shape
            "ShapeName" => ViewModel.SolidDimensions.All(s => string.IsNullOrWhiteSpace(s.ShapeName)),

            // Default: don't exclude
            _ => false
        };
    }

    private void SolidDataGrid_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        // Handle selection from either Metric or Imperial DataGrid
        var dataGrid = sender as DataGrid;
        if (dataGrid?.SelectedItem is SolidDimensions selected)
        {
            // Populate ViewModel properties
            ViewModel.LengthMM = ViewModel.SelectedUnitValue == UnitSystem.Metric ? selected.Length_MM : selected.Length_IN;
            ViewModel.WidthMM = ViewModel.SelectedUnitValue == UnitSystem.Metric ? selected.Width_MM : selected.Width_IN;
            ViewModel.HeightMM = ViewModel.SelectedUnitValue == UnitSystem.Metric ? selected.Height_MM : selected.Height_IN;
            ViewModel.ThicknessMM = ViewModel.SelectedUnitValue == UnitSystem.Metric ? selected.Thickness_MM : selected.Thickness_IN;
            ViewModel.RadiusMM = ViewModel.SelectedUnitValue == UnitSystem.Metric ? selected.Radius_MM : selected.Radius_IN;
            ViewModel.Radius1MM = ViewModel.SelectedUnitValue == UnitSystem.Metric ? selected.Radius1_MM : selected.Radius1_IN;
            ViewModel.Radius2MM = ViewModel.SelectedUnitValue == UnitSystem.Metric ? selected.Radius2_MM : selected.Radius2_IN;
            ViewModel.CylinderHeightMM = ViewModel.SelectedUnitValue == UnitSystem.Metric ? selected.CylinderHeight_MM : selected.CylinderHeight_IN;
            ViewModel.XOffsetMM = ViewModel.SelectedUnitValue == UnitSystem.Metric ? selected.XOffset_MM : selected.XOffset_IN;
            ViewModel.YOffsetMM = ViewModel.SelectedUnitValue == UnitSystem.Metric ? selected.YOffset_MM : selected.YOffset_IN;
            ViewModel.ZOffsetMM = ViewModel.SelectedUnitValue == UnitSystem.Metric ? selected.ZOffset_MM : selected.ZOffset_IN;
            ViewModel.XRotate = selected.XRotate;  // Add rotation
            ViewModel.YRotate = selected.YRotate;
            ViewModel.ZRotate = selected.ZRotate;
            ViewModel.SelectedSolidType = selected.SolidType!;
            ViewModel.SelectedFilament = Enum.Parse<FilamentType>(selected.Material!, ignoreCase: true);
            ViewModel.Name = selected.Name;
            ViewModel.Description = selected.Description ?? string.Empty;
            ViewModel.SelectedOperationType = Enum.Parse<OperationType>(selected.OperationType, ignoreCase: true);
            ViewModel.SurfaceFilePath = selected.SurfaceFilePath ?? string.Empty;
            ViewModel.SurfaceInvert = selected.SurfaceInvert == 1;
            ViewModel.SurfaceCenter = selected.SurfaceCenter == 1;
            ViewModel.SurfaceScaleX = selected.ScaleX;
            ViewModel.SurfaceScaleY = selected.ScaleY;
            ViewModel.SurfaceScaleZ = selected.ScaleZ;
            ViewModel.TextInput = selected.TextContent;
            ViewModel.TextAlign = selected.TextHAlign;
            ViewModel.VerticalAlign = selected.TextVAlign;
            ViewModel.FontInput = selected.FontStyle;
            ViewModel.TextSize = selected.TextSize;
            ViewModel.TextDirection = selected.TextDirection;
            ViewModel.LanguageInput = selected.LanguageInput!;

            // Check if the color is a hex code (contains '#') and set IsColorFromHex accordingly
            bool isHexColor = !string.IsNullOrWhiteSpace(selected.ModuleColor) && selected.ModuleColor.Contains('#');
            if (isHexColor)
            {
                ViewModel.IsColorFromHex = true;
                ViewModel.OpenSCADColorHex = selected.ModuleColor;
            }
            else
            {
                ViewModel.IsColorFromHex = false;
                ViewModel.SelectedOpenSCADColor = string.IsNullOrWhiteSpace(selected.ModuleColor) ? OpenScadColor.Silver : Enum.Parse<OpenScadColor>(selected.ModuleColor, ignoreCase: true);
                ViewModel.OpenSCADColorHex = string.Empty;
            }
            
            ViewModel.LayerIntValue = selected.Layer;
            ViewModel.AlphaIntValue = selected.Alpha;
            ViewModel.SelectedPolyhedron = ViewModel.AvailablePolyhedrons?.FirstOrDefault(p=>p.Name == selected.ShapeName);

            // Highlight corresponding module row based on ModuleName
            if (!string.IsNullOrWhiteSpace(selected.ModuleName))
                HighlightModuleRow(selected.ModuleName);
        }
    }

    private void ClearButton_Click(object? sender, RoutedEventArgs e) => ViewModel.ClearInputs();
    private async void CreateButton_Click(object? sender, RoutedEventArgs e) => await ViewModel.CreateObjectAsync();
    private void ClearObjectButton_Click(object? sender, RoutedEventArgs e) => ViewModel.ClearObject();
    private async void CreateModulesButton_Click(object? sender, RoutedEventArgs e)
    {
        ViewModel.ClearInputs();  // Prevent conversions from inputs from the previous solid created or selected in the datagrid from being applied to the new modules created
        await ViewModel.GetDimensionsParts();

        if (ViewModel.SolidDimensions.Any())
        {
            await ViewModel.CreateUnionModuleAndRefreshAsync();
            await ViewModel.CreateDifferenceModuleAndRefreshAsync();
            await ViewModel.CreateIntersectionModuleAndRefreshAsync();
        }
    }

    private async void RemoveApplyAxisButton_Click(object? sender, RoutedEventArgs e)
    {
        ViewModel.RemoveAxis = !ViewModel.RemoveAxis;
        await ViewModel.UpdateAxisTranslateAsync();
    }

    private async void ObjectToScadFilesButton_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            await ViewModel.ObjectToScadFilesAsync();
        }
        catch
        {
            Console.WriteLine("Error exporting object to SCAD files.");
        }

    }

    private async void ApplyAxisButton_Click(object? sender, RoutedEventArgs e) => await ViewModel.CreateAxis();

    private async void GetObjectButton_Click(object? sender, RoutedEventArgs e) => await ViewModel.GetDimensionsParts();

    private async void UpdateAxisPositionButton_Click(object? sender, RoutedEventArgs e) => await ViewModel.UpdateAxisTranslateAsync();

    private void ChangeAxisButton_Click(object? sender, RoutedEventArgs e)
    {
        ViewModel.AxisStored = false;
        ViewModel.AxesSelectEnabled = true;      
    }

    private void HighlightModuleRow(string moduleName)
    {
        // Clear all previous selections first
        ModulesDataGrid.SelectedItem = null;

        // Find and select the matching module in the appropriate DataGrid
        var module = ViewModel.ModuleDimensions?.FirstOrDefault(m => m.Name == moduleName);
        if (module != null)
        {
            ModulesDataGrid.SelectedItem = module;
            ModulesDataGrid.ScrollIntoView(module, null);
        }
    }

    private void AdjustLayoutForNarrowScreen()
    {
        // Find the ScrollViewer by name
        var solidsSection = this.FindControl<ScrollViewer>("SolidsSection");
        if (solidsSection != null)
        {
            // Move Solids to bottom row (row 5), spanning both columns
            Grid.SetRow(solidsSection, 5);
            Grid.SetColumn(solidsSection, 0);
            Grid.SetColumnSpan(solidsSection, 2);
            Grid.SetRowSpan(solidsSection, 1);
        }
    }

    private void AdjustLayoutForWideScreen()
    {
        // Find the ScrollViewer by name
        var solidsSection = this.FindControl<ScrollViewer>("SolidsSection");
        if (solidsSection != null)
        {
            // Restore Solids to right column (column 1)
            Grid.SetRow(solidsSection, 0);
            Grid.SetColumn(solidsSection, 1);
            Grid.SetRowSpan(solidsSection, 5);
            Grid.SetColumnSpan(solidsSection, 1);
        }
    }

    // Clean up event subscription when control is unloaded
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);

        // Dispose the observable subscription
        _clientSizeObserver?.Dispose();
        _clientSizeObserver = null;
        _parentWindow = null;
    }

    private async void BrowseFileButton_Click(object? sender, RoutedEventArgs e)
    {
        IReadOnlyList<IStorageFile> files = Array.Empty<IStorageFile>();

        if (DataContext is not ScadObjectViewModel viewModel)
            return;

        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel == null)
            return;

        // If user has already moved an image into the app's environment, to avoid duplication, the user can select the same image again, but if the SurfaceFilePath is empty, we can prompt them to select a file.
        // Also helps with tutorial for where to file select the surface file for the first time.
        string _surfaceFilePath = viewModel.SurfaceFilePath ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(_surfaceFilePath))
        {
            files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                SuggestedStartLocation = await topLevel.StorageProvider.TryGetFolderFromPathAsync(Path.GetDirectoryName(_surfaceFilePath)!),
                Title = "Select Surface File",
                AllowMultiple = false,
                FileTypeFilter = new[]
            {
                new FilePickerFileType("Images")
                {
                    Patterns = new[] { "*.png", "*.svg", "*.bmp" }
                },
                new FilePickerFileType("Data Files")
                {
                    Patterns = new[] { "*.dat", "*.txt", "*.csv" }
                },
                new FilePickerFileType("All Files")
                {
                    Patterns = new[] { "*.*" }
                }
            }
            });
        }
        else
        {
            files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Select Surface File",
                AllowMultiple = false,
                FileTypeFilter = new[]
            {
                new FilePickerFileType("Images")
                {
                    Patterns = new[] { "*.png", "*.svg", "*.bmp" }
                },
                new FilePickerFileType("Data Files")
                {
                    Patterns = new[] { "*.dat", "*.txt", "*.csv" }
                },
                new FilePickerFileType("All Files")
                {
                    Patterns = new[] { "*.*" }
                }
            }
            });
        }
        

        if (files.Count > 0)
        {
            viewModel.SurfaceFilePath = files[0].Path.LocalPath;
            ViewModel.LoadPngDimensions(viewModel.SurfaceFilePath); // Get the original dimensions of the image
        }
    }
}