using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using Avalonia.VisualTree;
using Microsoft.Extensions.DependencyInjection;
using NetGenCAD.Core.Primitives;
using NetGenCAD.Designer.Repositories;
using NetGenCAD.UI.ViewModels;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using static NetGenCAD.Core.Measurements.Selector;

namespace NetGenCAD.UI.Views;

public partial class ScadShapeView : UserControl, INotifyPropertyChanged
{
    private ScadShapeViewModel ViewModel => (ScadShapeViewModel)DataContext!;
    private Window? _parentWindow;
    private IDisposable? _clientSizeObserver;
    private bool _isDataGridPointsLoaded = false;
    private bool _isDataGridFacesLoaded = false;

    // Adjust based on your needs:
    // - 1200: Wraps earlier for smaller screens
    // - 1400: Current setting (good for most laptops)
    // - 1600: Only wraps for tablet/small screens
    private const double WRAP_THRESHOLD_WIDTH = 1920;

    public ScadShapeView()
    {
        InitializeComponent();
        DataContext = App.Services!.GetRequiredService<ScadShapeViewModel>();
        
        // Add action columns to DataGrids after UI is initialized
        this.Loaded += (s, e) =>
        {
            // Ensure it is only added the first time
            if (!_isDataGridPointsLoaded)
            {
                PointsDataGrid.Columns.Add(CreateDeleteColumn());
                PointsDataGridImperial.Columns.Add(CreateDeleteColumn());
                _isDataGridPointsLoaded = true;
            }
            if (!_isDataGridFacesLoaded)
            {
                FacesDataGrid.Columns.Add(CreateDeleteColumn());
                _isDataGridFacesLoaded = true;
            }
        };

        // Wait for the control to be attached to the visual tree to access the parent window
        this.AttachedToVisualTree += ScadShapeView_AttachedToVisualTree;
    }

    private void ScadShapeView_AttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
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
        PointsDataGrid.MaxHeight = maxHeight;
        PointsDataGridImperial.MaxHeight = maxHeight;
        FacesDataGrid.MaxHeight = maxHeight;
        ShapeDimensionsDataGrid.MaxHeight = maxHeight * 0.5;
        ShapeDimensionsDataGridImperial.MaxHeight = maxHeight * 0.5;
    }

    private void AdjustLayoutBasedOnWindowWidth(double windowWidth)
    {
        if (windowWidth < WRAP_THRESHOLD_WIDTH)
        {
            // Stack vertically when the window is narrow
            Grid.SetRow(PointsSection, 5);
            Grid.SetColumn(PointsSection, 0);
            Grid.SetColumnSpan(PointsSection, 2);
            Grid.SetRowSpan(PointsSection, 1);
        }
        else
        {
            // Side-by-side on wider screens
            Grid.SetRow(PointsSection, 0);
            Grid.SetColumn(PointsSection, 1);
            Grid.SetColumnSpan(PointsSection, 1);
            Grid.SetRowSpan(PointsSection, 6);
        }
    }

    private DataGridTemplateColumn CreateDeleteColumn() =>
        DataGridButtonColumns.Delete<PolyhedronDimensions>(p => ViewModel.DeleteSelectedItemAsync(p));

    // Calling functions from View to ViewModel
    private void ClearButton_Click(object? sender, RoutedEventArgs e) => ViewModel.ClearInputs();
    private void ClearShapeButton_Click(object? sender, RoutedEventArgs e) => ViewModel.ClearShape();
    private async void ImportShapeButton_Click(object? sender, RoutedEventArgs e) => await ViewModel.RefreshDimensionPolyhedronPartsAsync();
    private void ViewPointsFacesButton_Click(object? sender, RoutedEventArgs e) => ViewModel.ShowShapeScadCode();
    private async void PreviewShapeButton_Click(object? sender, RoutedEventArgs e) => await ViewModel.ShowShapePreviewAsync();
    private void UpdatePointsFaceIdsButton_Click(object? sender, RoutedEventArgs e) => ViewModel.UpdatePolyhedronIds();
    private async void SaveShapeButton_Click(object? sender, RoutedEventArgs e) => await ViewModel.CreateNewShapeModuleAsync();
    private async void UpdateSolidDimensionsButton_Click(object? sender, RoutedEventArgs e) => await ViewModel.UpdateSolidDimensionsAsync();

    // Clean up event subscription when control is unloaded
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);

        // Dispose the observable subscription
        _clientSizeObserver?.Dispose();
        _clientSizeObserver = null;
        _parentWindow = null;
    }

    private async void CreatePolyhedronButton_Click(object? sender, RoutedEventArgs e) => await ViewModel.CreatePolyhedron();
    private async void ApplyAxisButton_Click(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is ScadShapeViewModel viewModel)
        {
            await viewModel.CreateAxis();
        }
    }

    private async void UpdateAxisPositionButton_Click(object? sender, RoutedEventArgs e) => await ViewModel.UpdateAxisTranslateAsync();

    private void ChangeAxisButton_Click(object? sender, RoutedEventArgs e)
    {
        ViewModel.AxisStored = false;
        ViewModel.AxesSelectEnabled = true;
    }

    // ====== POINTS DataGrid Methods ======
    private sealed record ColumnLayout(
        HashSet<string> Excluded,
        Dictionary<string, string> Headers,
        Dictionary<string, int> Order,
        int DefaultIndex);

    private static ColumnLayout PointsLayout(string unit, string suffix, string otherSuffix) => new(
        ["Id", "Name", "CreatedAt", "OSCADMethod", "PointX" + otherSuffix, "PointY" + otherSuffix, "PointZ" + otherSuffix, "Face", "FaceId", "ShapeDimensionsId"],
        new()
        {
            ["PointX" + suffix] = $"X ({unit})",
            ["PointY" + suffix] = $"Y ({unit})",
            ["PointZ" + suffix] = $"Z ({unit})",
            ["PolyhedronOperationType"] = "Apply To",
            ["PointsId"] = "Point ID",
        },
        new()
        {
            ["PolyhedronOperationType"] = 1,
            ["Description"] = 2,
            ["PointsId"] = 3,
            ["PointX" + suffix] = 4,
            ["PointY" + suffix] = 5,
            ["PointZ" + suffix] = 6,
        },
        DefaultIndex: 1);

    private static readonly ColumnLayout MetricPointsLayout = PointsLayout("mm", "_MM", "_IN");
    private static readonly ColumnLayout ImperialPointsLayout = PointsLayout("in", "_IN", "_MM");

    private static readonly ColumnLayout FacesLayout = new(
        ["Id", "CreatedAt", "OSCADMethod", "PointX_MM", "PointX_IN", "PointY_MM", "PointY_IN", "PointZ_MM", "PointZ_IN", "PointsId", "Name", "ShapeDimensionsId"],
        new()
        {
            ["Face"] = "Face Points",
            ["FaceId"] = "Face ID",
            ["PolyhedronOperationType"] = "Apply To",
        },
        new()
        {
            ["PolyhedronOperationType"] = 2,
            ["Description"] = 3,
            ["FaceId"] = 4,
            ["Face"] = 5,
        },
        DefaultIndex: 3);

    private static void ApplyLayout(ColumnLayout layout, DataGridAutoGeneratingColumnEventArgs e)
    {
        NumericDataGridTextColumn.Apply(e);

        if (layout.Excluded.Contains(e.PropertyName))
        {
            e.Cancel = true;
            return;
        }

        if (layout.Headers.TryGetValue(e.PropertyName, out var header))
            e.Column.Header = header;

        if (e.Column is DataGridTextColumn textColumn)
        {
            textColumn.FontSize = 12;
            if (e.PropertyName == "PolyhedronOperationType")
                textColumn.FontWeight = FontWeight.SemiBold;
        }

        e.Column.DisplayIndex = layout.Order.TryGetValue(e.PropertyName, out var index) ? index : layout.DefaultIndex;
    }

    // ====== POINTS / FACES DataGrid Methods ======
    private void DataGrid_AutoGeneratingColumnPoints(object? sender, DataGridAutoGeneratingColumnEventArgs e) =>
        ApplyLayout(MetricPointsLayout, e);

    private void DataGrid_AutoGeneratingColumnPointsImperial(object? sender, DataGridAutoGeneratingColumnEventArgs e) =>
        ApplyLayout(ImperialPointsLayout, e);

    private void DataGrid_AutoGeneratingColumnFaces(object? sender, DataGridAutoGeneratingColumnEventArgs e) =>
        ApplyLayout(FacesLayout, e);

    // ====== Selection Changed Handlers ======
    private void PointsDataGrid_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        // Handle selection from either Metric or Imperial Points DataGrid
        var dataGrid = sender as DataGrid;
        if (dataGrid?.SelectedItem is PolyhedronDimensions selected && selected.PolyhedronOperationType == "Points")
        {
            PopulatePointsFields(selected);
        }
    }

    private void FacesDataGrid_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        // Handle selection from Faces DataGrid
        var dataGrid = sender as DataGrid;
        if (dataGrid?.SelectedItem is PolyhedronDimensions selected && selected.PolyhedronOperationType == "Faces")
        {
            PopulateFacesFields(selected);
        }
    }

    private void PopulatePointsFields(PolyhedronDimensions selected)
    {
        // Populate ViewModel properties based on selected unit system
        ViewModel.PointXMM = ViewModel.SelectedUnitValue == UnitSystem.Metric ? selected.PointX_MM : selected.PointX_IN;
        ViewModel.PointYMM = ViewModel.SelectedUnitValue == UnitSystem.Metric ? selected.PointY_MM : selected.PointY_IN;
        ViewModel.PointZMM = ViewModel.SelectedUnitValue == UnitSystem.Metric ? selected.PointZ_MM : selected.PointZ_IN;
        ViewModel.PointsId = selected.PointsId;
        ViewModel.Name = selected.Name;
        ViewModel.Description = selected.Description ?? string.Empty;
        ViewModel.SelectedPolyhedronOperationType = System.Enum.Parse<PolyhedronOperationType>(selected.PolyhedronOperationType, ignoreCase: true);
    }

    private void PopulateFacesFields(PolyhedronDimensions selected)
    {
        // Populate ViewModel properties for faces
        ViewModel.FaceId = selected.FaceId;
        ViewModel.FacePoints = selected.Face ?? string.Empty;
        ViewModel.Name = selected.Name;
        ViewModel.Description = selected.Description ?? string.Empty;
        ViewModel.SelectedPolyhedronOperationType = System.Enum.Parse<PolyhedronOperationType>(selected.PolyhedronOperationType, ignoreCase: true);
    }

    private static readonly HashSet<string> MetricShapeExcluded =
        ["Id", "BoxLength_IN", "BoxWidth_IN", "BoxHeight_IN", "SurfaceArea_IN2", "Volume_IN3", "Description", "CreatedAt", "OSCADMethod"];

    private static readonly HashSet<string> ImperialShapeExcluded =
        ["Id", "BoxLength_MM", "BoxWidth_MM", "BoxHeight_MM", "SurfaceArea_CM2", "Volume_CM3", "Description", "CreatedAt", "OSCADMethod"];

    private static void ApplyShapeDimensionsColumn(HashSet<string> excluded, DataGridAutoGeneratingColumnEventArgs e)
    {
        NumericDataGridTextColumn.Apply(e);

        if (e.Column is DataGridTextColumn textColumn)
            textColumn.FontSize = 12;

        if (excluded.Contains(e.PropertyName))
        {
            e.Cancel = true;
            return;
        }

        // "_IN" is replaced before "_IN2" and "_IN3", so those keep their existing " (in)2" / " (in)3" headers
        if (e.Column.Header is string header)
        {
            e.Column.Header = header
                .Replace("_IN", " (in)")
                .Replace("_IN2", " (in²)")
                .Replace("_IN3", " (in³)")
                .Replace("_MM", " (mm)")
                .Replace("_CM2", " (cm²)")
                .Replace("_CM3", " (cm³)")
                .Replace("NumberOfVertices", "Vertices")
                .Replace("NumberOfFaces", "Faces")
                .Replace("NumberOfEdges", "Edges")
                .Replace("CreatedAt", "Created")
                .Replace("Volume", "V")
                .Replace("SurfaceArea", "A")
                .Replace("Length", "L")
                .Replace("Width", "W")
                .Replace("Height", "H")
                .Replace("Box", "b");
        }
    }

    private void DataGrid_AutoGeneratingColumnShapeDimensions(object? sender, DataGridAutoGeneratingColumnEventArgs e) =>
        ApplyShapeDimensionsColumn(MetricShapeExcluded, e);

    private void DataGrid_AutoGeneratingColumnShapeDimensionsImperial(object? sender, DataGridAutoGeneratingColumnEventArgs e) =>
        ApplyShapeDimensionsColumn(ImperialShapeExcluded, e);
}
