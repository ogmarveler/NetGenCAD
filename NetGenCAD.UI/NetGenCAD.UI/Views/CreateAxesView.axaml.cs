using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Microsoft.Extensions.DependencyInjection;
using NetGenCAD.Axis.Scad.Models;
using NetGenCAD.Axis.Scad.Utility;
using NetGenCAD.Core.Measurements;
using NetGenCAD.UI.Converters;
using NetGenCAD.UI.ViewModels;
using System;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text;

namespace NetGenCAD.UI.Views;

public partial class CreateAxesView : UserControl, INotifyPropertyChanged
{
    private CreateAxesViewModel ViewModel => (CreateAxesViewModel)DataContext!;
    private Window? _parentWindow;
    private IDisposable? _clientSizeObserver;
    // Widescreen - 2K and 4K monitors, no wrap
    private const double WRAP_THRESHOLD_WIDTH = 2560;

    // Track if we've added the button columns
    private bool _metricButtonColumnAdded = false;
    private bool _imperialButtonColumnAdded = false;

    public CreateAxesView()
    {
        InitializeComponent();
        DataContext = App.Services!.GetRequiredService<CreateAxesViewModel>();

        // Wait for the control to be attached to the visual tree to access the parent window
        this.AttachedToVisualTree += CreateAxesView_AttachedToVisualTree;

        // Set fixed DataGrid widths after XAML is initialized
        SetDataGridWidths();

        // Subscribe to Loaded events to add button columns after ItemsSource is bound
        AxesListMetric.Loaded += MetricDataGrid_Loaded;
        AxesListImperial.Loaded += ImperialDataGrid_Loaded;
    }

    private void MetricDataGrid_Loaded(object? sender, RoutedEventArgs e)
    {
        if (sender is DataGrid dataGrid && !_metricButtonColumnAdded)
        {
            AddButtonColumns(dataGrid);
            _metricButtonColumnAdded = true;
        }
    }

    private void ImperialDataGrid_Loaded(object? sender, RoutedEventArgs e)
    {
        if (sender is DataGrid dataGrid && !_imperialButtonColumnAdded)
        {
            AddButtonColumns(dataGrid);
            _imperialButtonColumnAdded = true;
        }
    }

    private void AddButtonColumns(DataGrid dataGrid)
    {
        dataGrid.Columns.Insert(0, DataGridButtonColumns.Delete<GeneratedModule>(m => ViewModel.DeleteAxisAsync(m), wide: true));
        dataGrid.Columns.Add(DataGridButtonColumns.View<GeneratedModule>(m =>
        {
            if (m.CallingMethod != null)
                ShowCallingMethodModal(m);
        }));
    }

    private void ShowCallingMethodModal(GeneratedModule? module)
    {
        var sb = new StringBuilder();
        sb.AppendLine("// If calling the axis in an object file. Translate function can move the axis around the object");
        sb.AppendLine("use <../Axes/axes.scad>;");  // For NetGenCAD.UI where nested folder scad files are used. NetGenCAD-Axis may be slightly different
        sb.AppendLine($"translate ([0, 0, 0])  {module?.CallingMethod}");
        sb.AppendLine();
        sb.AppendLine($"{new string('-', 40)} Axes Module OSCAD {new string('-', 40)}");
        sb.AppendLine();
        sb.AppendLine($"{module?.AxesOscadMethod}");
        sb.AppendLine($"{new string('-', 40)} Axis OSCAD {new string('-', 40)}");
        sb.AppendLine();
        sb.AppendLine(module?.IncludeMethod);


        // Set ViewModel properties for the modal
        ViewModel.ModalTitle = $"{StringFunctions.FormatAxisDisplay(module?.CallingMethod)}";
        ViewModel.ModalContent = sb.ToString();
        ViewModel.IsModalOpen = true;
    }

    private void SetDataGridWidths()
    {
        foreach (var grid in new[] { AxesListMetric, AxesListImperial })
        {
            grid.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left;
            grid.MinWidth = 960;
        }
    }

    private void CreateAxesView_AttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        _parentWindow = this.FindAncestorOfType<Window>();

        if (_parentWindow != null)
        {
            _clientSizeObserver = _parentWindow.GetObservable(Window.ClientSizeProperty)
                .Subscribe(size => AdjustLayoutBasedOnWindowWidth(size.Width));

            AdjustLayoutBasedOnWindowWidth(_parentWindow.ClientSize.Width);
        }
    }

    // Minimum window width (DIPs) at which an optional column is shown. Unlisted columns are always shown
    // (AxisColor, AxisId, CallingMethod).
    private static double GetColumnMinWidth(string propertyName) => propertyName switch
    {
        nameof(GeneratedModule.RangeX) or nameof(GeneratedModule.RangeY) or nameof(GeneratedModule.RangeZ) => 1700,
        nameof(GeneratedModule.Unit) or nameof(GeneratedModule.Theme) => 1500,
        nameof(GeneratedModule.Volume) or nameof(GeneratedModule.AxisColor) => 1200,
        //nameof(GeneratedModule.MinX) or nameof(GeneratedModule.MaxX) => 1000,
        //nameof(GeneratedModule.MinY) or nameof(GeneratedModule.MaxY) => 1000,
        //nameof(GeneratedModule.MinZ) or nameof(GeneratedModule.MaxZ) => 1000,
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
            AdjustLayoutForNarrowScreen();
        }
        else
        {
            AdjustLayoutForWideScreen();
        }
    }

    private async void CreateCustomAxis(object? sender, RoutedEventArgs e) => await ViewModel.CreateCustomAxisAsync();

    private async void ClearInputsAsync(object? sender, RoutedEventArgs e)
    {
        AxesListMetric.SelectedItem = null;
        AxesListImperial.SelectedItem = null;
        await ViewModel.ClearInputs();
    }

    private async void ViewAxisOutputButton_Click(object? sender, RoutedEventArgs e) => await ViewModel.ShowAxisPreviewAsync();

    private async void PreviewColor_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (DataContext is CreateAxesViewModel viewModel)
            await viewModel.RefreshPreviewColorAsync();
    }

    private async void PreviewColorHex_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is CheckBox checkBox && DataContext is CreateAxesViewModel viewModel)
        {
            viewModel.IsPreviewColorFromHex = checkBox.IsChecked == true;
            await viewModel.RefreshPreviewColorAsync();
        }
    }

    private async void PreviewColorHex_TextChanged(object? sender, TextChangedEventArgs e)
    {
        if (sender is TextBox textBox && DataContext is CreateAxesViewModel viewModel)
        {
            viewModel.PreviewColorHex = textBox.Text ?? string.Empty;
            await viewModel.RefreshPreviewColorAsync();
        }
    }

    private async void Alpha_TextChanged(object? sender, TextChangedEventArgs e)
    {
        if (sender is TextBox textBox && DataContext is CreateAxesViewModel viewModel)
        {
            viewModel.AlphaText = textBox.Text ?? string.Empty;
            await viewModel.RefreshPreviewColorAsync();
        }
    }

    private async void SaveMirroredAxisButton_Click(object? sender, RoutedEventArgs e)
    {
        await ViewModel.SaveMirroredAxisAsync();
    }

    private async void MirrorZ_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is CheckBox checkBox)
        {
            await ViewModel.SetPreviewMirrorZAsync(checkBox.IsChecked == true);
        }
    }

    private async void AxisPreviewCorner_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Tag: string tag } && Enum.TryParse<AxisPreviewCorner>(tag, out var corner))
            await ViewModel.SetPreviewCornerAsync(corner);
    }

    private async void DeleteAxisButton_Click(object? sender, RoutedEventArgs e)
    {
        // Check each DataGrid for a selected item
        object? selectedItem = AxesListMetric.SelectedItem
                            ?? AxesListImperial.SelectedItem;

        if (selectedItem != null)
        {
            await ViewModel.DeleteAxisAsync(selectedItem);
        }
    }

    /// <summary>
    /// MVU-style: Simple column customization without adding custom columns
    /// Avoids stateful column tracking and duplication issues
    /// </summary>
    [RequiresDynamicCode("Calls Avalonia.Data.Binding.Binding(String)")]
    [RequiresUnreferencedCode("Calls Avalonia.Data.Binding.Binding(String)")]
    private void DataGrid_AutoGeneratingColumnImperial(object? sender, DataGridAutoGeneratingColumnEventArgs e)
    {
        // List of columns to exclude from display - Hide Metric columns for Imperial view
        var excludedColumns = new[] { "AxesOscadMethod", "AxisColorAlpha", "ColorFromHex", "IncludeMethod" };

        if (excludedColumns.Contains(e.PropertyName))
        {
            e.Cancel = true;
            return;
        }

        // Customize CallingMethod column to show formatted axis display
        if (e.PropertyName == nameof(Axis.Scad.Models.GeneratedModule.CallingMethod))
        {
            // Create a custom DataGridTextColumn with value formatting for "Axis Display"
            var axisDisplayColumn = new DataGridTextColumn
            {
                Header = "Axis Display",
                Width = new DataGridLength(320),
                CanUserResize = false,
                IsReadOnly = true,
                Binding = new Binding(nameof(Axis.Scad.Models.GeneratedModule.CallingMethod))
                {
                    Mode = BindingMode.OneWay,
                    Converter = new AxisDisplayConverter()
                }
            };

            // Replace the auto-generated column with Axis Display
            e.Column = axisDisplayColumn;
            return;
        }

        NumericDataGridTextColumn.Apply(e, force: true);

        if (e.PropertyName == nameof(GeneratedModule.AxisColor) && e.Column is DataGridTextColumn colorColumn)
        {
            e.Column = new ColorDataGridTextColumn
            {
                Binding = colorColumn.Binding,
                ClipboardContentBinding = colorColumn.ClipboardContentBinding,
                SortMemberPath = colorColumn.SortMemberPath,
                IsReadOnly = true
            };
        }

        if (e.PropertyName == nameof(GeneratedModule.Volume) && e.Column is DataGridTextColumn volumeColumn)
        {
            e.Column = new VolumeDataGridTextColumn
            {
                Binding = volumeColumn.Binding,
                ClipboardContentBinding = volumeColumn.ClipboardContentBinding,
                SortMemberPath = volumeColumn.SortMemberPath,
                IsReadOnly = true
            };
        }

        // Customize headers with unicode symbols
        e.Column.Header = e.PropertyName switch
        {
            nameof(Axis.Scad.Models.GeneratedModule.Unit) => "Unit",
            nameof(Axis.Scad.Models.GeneratedModule.Theme) => "Theme",
            nameof(Axis.Scad.Models.GeneratedModule.RangeX) => "ΔX",
            nameof(Axis.Scad.Models.GeneratedModule.RangeY) => "ΔY",
            nameof(Axis.Scad.Models.GeneratedModule.RangeZ) => "ΔZ",
            nameof(Axis.Scad.Models.GeneratedModule.MinX) => "Xₘᵢₙ",
            nameof(Axis.Scad.Models.GeneratedModule.MaxX) => "Xₘₐₓ",
            nameof(Axis.Scad.Models.GeneratedModule.MinY) => "Yₘᵢₙ",
            nameof(Axis.Scad.Models.GeneratedModule.MaxY) => "Yₘₐₓ",
            nameof(Axis.Scad.Models.GeneratedModule.MinZ) => "Zₘᵢₙ",
            nameof(Axis.Scad.Models.GeneratedModule.MaxZ) => "Zₘₐₓ",
            nameof(Axis.Scad.Models.GeneratedModule.Volume) => "Volume",
            nameof(Axis.Scad.Models.GeneratedModule.AxisColor) => "Color",
            nameof(Axis.Scad.Models.GeneratedModule.AxisColorAlpha) => "Alpha",
            nameof(Axis.Scad.Models.GeneratedModule.AxisId) => "ID",
            _ => e.PropertyName
        };

        e.Column.Width = new DataGridLength(e.PropertyName switch
        {
            nameof(GeneratedModule.Unit) => 70,
            nameof(GeneratedModule.Theme) => 90,
            nameof(GeneratedModule.Volume) => 115,
            nameof(GeneratedModule.AxisId) => 60,
            nameof(GeneratedModule.AxisColor) => 145,
            _ => 75
        });

        e.Column.CanUserResize = false;

        var minWidth = GetColumnMinWidth(e.PropertyName);
        if (minWidth > 0)
        {
            _columnMinWidths[e.Column] = minWidth;
            e.Column.IsVisible = _lastWindowWidth <= 0 || _lastWindowWidth >= minWidth;
        }
    }

    private sealed class ColorDataGridTextColumn : NumericDataGridTextColumn
    {
        protected override Control GenerateElement(DataGridCell cell, object dataItem)
        {
            var element = base.GenerateElement(cell, dataItem);
            if (element is TextBlock textBlock)
                textBlock.TextWrapping = TextWrapping.NoWrap;
            return element;
        }
    }

    private sealed class VolumeDataGridTextColumn : NumericDataGridTextColumn
    {
        protected override Control GenerateElement(DataGridCell cell, object dataItem)
        {
            var element = base.GenerateElement(cell, dataItem);
            if (dataItem is GeneratedModule axis)
            {
                var volume = axis.RangeX * axis.RangeY * axis.RangeZ;
                var scaledVolume = axis.Unit == "mm"
                    ? VolumeConverter.ConvertMm3ToM3(volume)
                    : VolumeConverter.ConvertIn3ToFt3(volume);
                ToolTip.SetTip(element, $"Volume Scale: {scaledVolume:G} {(axis.Unit == "mm" ? "m³" : "ft³")}");
            }
            return element;
        }
    }

    [RequiresUnreferencedCode("Calls NetGenCAD.UI.Views.CreateAxesView.DataGrid_AutoGeneratingColumnImperial(Object, DataGridAutoGeneratingColumnEventArgs)")]
    [RequiresDynamicCode("Calls NetGenCAD.UI.Views.CreateAxesView.DataGrid_AutoGeneratingColumnImperial(Object, DataGridAutoGeneratingColumnEventArgs)")]
    private void DataGrid_AutoGeneratingColumnMetric(object? sender, DataGridAutoGeneratingColumnEventArgs e)
    {
        // Same logic for both grids
        DataGrid_AutoGeneratingColumnImperial(sender, e);
    }

    private void HighlightAxisRow(DataGrid dataGrid, GeneratedModule selected)
    {
        var otherGrid = dataGrid == AxesListMetric ? AxesListImperial : AxesListMetric;
        otherGrid.SelectedItem = null;
        dataGrid.ScrollIntoView(selected, null);
    }

    private async void DataGridImperial_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is DataGrid dataGrid && dataGrid.SelectedItem is GeneratedModule selected)
        {
            HighlightAxisRow(dataGrid, selected);
            ViewModel.SelectAxis(selected, selected.Unit!);
            await ViewModel.ShowAxisPreviewAsync();
        }
    }

    private async void DataGridMetric_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is DataGrid dataGrid && dataGrid.SelectedItem is GeneratedModule selected)
        {
            HighlightAxisRow(dataGrid, selected);
            ViewModel.SelectAxis(selected, selected.Unit!);
            await ViewModel.ShowAxisPreviewAsync();
        }
    }

    private void AdjustLayoutForNarrowScreen()
    {
        Grid.SetRow(MetricAxisGrid, 2);
        Grid.SetColumn(MetricAxisGrid, 0);
        Grid.SetRowSpan(MetricAxisGrid, 1);
        Grid.SetColumnSpan(MetricAxisGrid, 2);
    }

    private void AdjustLayoutForWideScreen()
    {
        Grid.SetRow(MetricAxisGrid, 0);
        Grid.SetColumn(MetricAxisGrid, 1);
        Grid.SetRowSpan(MetricAxisGrid, 1);
        Grid.SetColumnSpan(MetricAxisGrid, 2);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _clientSizeObserver?.Dispose();
        _clientSizeObserver = null;
        _parentWindow = null;
    }
}