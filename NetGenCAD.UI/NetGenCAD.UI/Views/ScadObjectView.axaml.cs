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
        AddActionButtonColumnToSolidDataGrid();
        AddViewButtonColumnToSolidDataGrid();
        AddActionButtonColumnToSolidDataGridImperial();
        AddViewButtonColumnToSolidDataGridImperial();
        AddActionButtonColumnToModuleDataGrid();
        AddViewButtonColumnToModuleDataGrid();
        AddSolidCountColumnToModuleDataGrid();
    } 

    private void AddSolidCountColumnToModuleDataGrid()
    {
        FuncDataTemplate<object> CreateCountTemplate(Func<ModuleDimensions, int> getCount) =>
            new((item, _) => new TextBlock
            {
                Text = (item is ModuleDimensions module ? getCount(module) : 0).ToString(),
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                Margin = new Avalonia.Thickness(0), // Reduced Margin
                Padding = new Avalonia.Thickness(0),  // Reduced padding
                FontSize = 12
            });

        var sphereTemplate = CreateCountTemplate(module =>
            ViewModel.SolidDimensions.Count(s => s.ModuleDimensionsId == module.Id && s.SolidType == "Sphere"));
        var cubeTemplate = CreateCountTemplate(module =>
            ViewModel.SolidDimensions.Count(s => s.ModuleDimensionsId == module.Id && (s.SolidType == "Round Cube" || s.SolidType == "Cube")));
        var cylinderTemplate = CreateCountTemplate(module =>
            ViewModel.SolidDimensions.Count(s => s.ModuleDimensionsId == module.Id && (s.SolidType == "Round Cylinder" || s.SolidType == "Cylinder")));
        var shapeTemplate = CreateCountTemplate(module =>
            ViewModel.SolidDimensions.Count(s => s.ModuleDimensionsId == module.Id && s.SolidType == "Polyhedron"));
        var surfaceTemplate = CreateCountTemplate(module =>
            ViewModel.SolidDimensions.Count(s => s.ModuleDimensionsId == module.Id && s.SolidType == "Surface"));
        var textTemplate = CreateCountTemplate(module =>
            ViewModel.SolidDimensions.Count(s => s.ModuleDimensionsId == module.Id && s.SolidType == "Text"));
        var totalTemplate = CreateCountTemplate(module =>
            ViewModel.SolidDimensions.Count(s => s.ModuleDimensionsId == module.Id));  // Total count of all solid types for the module


        ModulesDataGrid.Columns.Add(new DataGridTemplateColumn
        {
            HeaderTemplate = new FuncDataTemplate<object>(
            (item, ns) => new TextBlock
            {
                Text = "Ball",
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                Margin = new Avalonia.Thickness(0), // Reduced Margin
                Padding = new Avalonia.Thickness(0),  // Reduced padding
                FontSize = 12,
            }),
            CellTemplate = sphereTemplate,
            CanUserSort = false,
            DisplayIndex = 5
        });
        ModulesDataGrid.Columns.Add(new DataGridTemplateColumn
        {
            HeaderTemplate = new FuncDataTemplate<object>(
            (item, ns) => new TextBlock
            {
                Text = "Cube",
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                Margin = new Avalonia.Thickness(0), // Reduced Margin
                Padding = new Avalonia.Thickness(0),  // Reduced padding
                FontSize = 12,
            }),
            CellTemplate = cubeTemplate,
            CanUserSort = false,
            DisplayIndex = 6
        });
        ModulesDataGrid.Columns.Add(new DataGridTemplateColumn
        {
            HeaderTemplate = new FuncDataTemplate<object>(
            (item, ns) => new TextBlock
            {
                Text = "Cyli",
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                Margin = new Avalonia.Thickness(0), // Reduced Margin
                Padding = new Avalonia.Thickness(0),  // Reduced padding
                FontSize = 12,
            }),
            CellTemplate = cylinderTemplate,
            CanUserSort = false,
            DisplayIndex = 7
        });
        ModulesDataGrid.Columns.Add(new DataGridTemplateColumn
        {
            HeaderTemplate = new FuncDataTemplate<object>(
            (item, ns) => new TextBlock
            {
                Text = "Poly",
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                Margin = new Avalonia.Thickness(0), // Reduced Margin
                Padding = new Avalonia.Thickness(0),  // Reduced padding
                FontSize = 12,
            }),
            CellTemplate = shapeTemplate,
            CanUserSort = false,
            DisplayIndex = 8
        });
        ModulesDataGrid.Columns.Add(new DataGridTemplateColumn
        {
            HeaderTemplate = new FuncDataTemplate<object>(
            (item, ns) => new TextBlock
            {
                Text = "Surf",
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                Margin = new Avalonia.Thickness(0), // Reduced Margin
                Padding = new Avalonia.Thickness(0),  // Reduced padding
                FontSize = 12,
            }),
            CellTemplate = surfaceTemplate,
            CanUserSort = false,
            DisplayIndex = 9
        });
        ModulesDataGrid.Columns.Add(new DataGridTemplateColumn
        {
            HeaderTemplate = new FuncDataTemplate<object>(
            (item, ns) => new TextBlock
            {
                Text = "Text",
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                Margin = new Avalonia.Thickness(0), // Reduced Margin
                Padding = new Avalonia.Thickness(0),  // Reduced padding
                FontSize = 12,
            }),
            CellTemplate = textTemplate,
            CanUserSort = false,
            DisplayIndex = 10
        });
        ModulesDataGrid.Columns.Add(new DataGridTemplateColumn
        {
            HeaderTemplate = new FuncDataTemplate<object>(
            (item, ns) => new TextBlock
            {
                Text = "All",
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                Margin = new Avalonia.Thickness(0), // Reduced Margin
                Padding = new Avalonia.Thickness(0),  // Reduced padding
                FontSize = 12,
            }),
            CellTemplate = totalTemplate,
            CanUserSort = false,
            DisplayIndex = 11
        });
    }

    // New method to add the view button column with clipboard icon
    private void AddViewButtonColumnToModuleDataGrid()
    {
        // Define the cell template with a button
        var buttonTemplate = new FuncDataTemplate<object>((item, scope) =>
        {
            var button = new Button
            {
                // Use PathIcon with document/clipboard geometry
                Content = new PathIcon
                {
                    Data = Geometry.Parse("M19,3H14.82C14.4,1.84 13.3,1 12,1C10.7,1 9.6,1.84 9.18,3H5A2,2 0 0,0 3,5V19A2,2 0 0,0 5,21H19A2,2 0 0,0 21,19V5A2,2 0 0,0 19,3M12,3A1,1 0 0,1 13,4A1,1 0 0,1 12,5A1,1 0 0,1 11,4A1,1 0 0,1 12,3M7,7H17V5H19V19H5V5H7V7M17,11H7V9H17V11M15,15H7V13H15V15Z"),
                    Width = 15,
                    Height = 15
                },
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Center,
                Background = Brushes.Transparent,
                Padding = new Thickness(4),
                MinWidth = 40,
                Height = 28
            };

            // Handle the button click
            button.Click += (s, e) =>
            {
                if (item is ModuleDimensions moduleItem)
                {
                    ViewModel.ShowOSCADModuleMethod(moduleItem);
                }
            };

            return button;
        });

        // Create the template column
        var viewColumn = new DataGridTemplateColumn
        {
            Header = "",
            Width = new DataGridLength(40),
            CellTemplate = buttonTemplate,
            CanUserSort = false,
            CanUserResize = false,
            DisplayIndex = 1 // Second column, after trash bin
        };

        // Add the column to the DataGrid
        ModulesDataGrid.Columns.Add(viewColumn);
    }

    private void AddViewButtonColumnToSolidDataGrid()
    {
        // Define the cell template with a button
        var buttonTemplate = new FuncDataTemplate<object>((item, scope) =>
        {
            var button = new Button
            {
                // Use PathIcon with document/clipboard geometry
                Content = new PathIcon
                {
                    Data = Geometry.Parse("M19,3H14.82C14.4,1.84 13.3,1 12,1C10.7,1 9.6,1.84 9.18,3H5A2,2 0 0,0 3,5V19A2,2 0 0,0 5,21H19A2,2 0 0,0 21,19V5A2,2 0 0,0 19,3M12,3A1,1 0 0,1 13,4A1,1 0 0,1 12,5A1,1 0 0,1 11,4A1,1 0 0,1 12,3M7,7H17V5H19V19H5V5H7V7M17,11H7V9H17V11M15,15H7V13H15V15Z"),
                    Width = 15,
                    Height = 15
                },
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Center,
                Background = Brushes.Transparent,
                Padding = new Thickness(4),
                MinWidth = 40,
                Height = 28
            };

            // Handle the button click
            button.Click += (s, e) =>
            {
                if (item is Designer.Repositories.SolidDimensions solidItem)
                {
                    ViewModel.ShowOSCADSolidMethod(solidItem);
                }
            };

            return button;
        });

        // Create the template column
        var viewColumn = new DataGridTemplateColumn
        {
            Header = "",
            Width = new DataGridLength(40),
            CellTemplate = buttonTemplate,
            CanUserSort = false,
            CanUserResize = false,
            Tag = 1,
            DisplayIndex = 1 // Second column, after trash bin
        };

        // Add the column to the DataGrid
        SolidDataGrid.Columns.Add(viewColumn);
    }

    private void AddViewButtonColumnToSolidDataGridImperial()
    {
        // Define the cell template with a button
        var buttonTemplate = new FuncDataTemplate<object>((item, scope) =>
        {
            var button = new Button
            {
                // Use PathIcon with document/clipboard geometry
                Content = new PathIcon
                {
                    Data = Geometry.Parse("M19,3H14.82C14.4,1.84 13.3,1 12,1C10.7,1 9.6,1.84 9.18,3H5A2,2 0 0,0 3,5V19A2,2 0 0,0 5,21H19A2,2 0 0,0 21,19V5A2,2 0 0,0 19,3M12,3A1,1 0 0,1 13,4A1,1 0 0,1 12,5A1,1 0 0,1 11,4A1,1 0 0,1 12,3M7,7H17V5H19V19H5V5H7V7M17,11H7V9H17V11M15,15H7V13H15V15Z"),
                    Width = 15,
                    Height = 15
                },
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Center,
                Background = Brushes.Transparent,
                Padding = new Thickness(4),
                MinWidth = 40,
                Height = 28
            };

            // Handle the button click
            button.Click += (s, e) =>
            {
                if (item is Designer.Repositories.SolidDimensions solidItem)
                {
                    ViewModel.ShowOSCADSolidMethod(solidItem);
                }
            };

            return button;
        });

        // Create the template column
        var viewColumn = new DataGridTemplateColumn
        {
            Header = "",
            Width = new DataGridLength(40),
            CellTemplate = buttonTemplate,
            CanUserSort = false,
            CanUserResize = false,
            Tag = 1,
            DisplayIndex = 1 // Second column, after trash bin
        };

        // Add the column to the DataGrid
        SolidDataGridImperial.Columns.Add(viewColumn);
    }

    // New method to add the trash bin button column to Module DataGrid
    private void AddActionButtonColumnToModuleDataGrid()
    {
        // Define the cell template with a button
        var buttonTemplate = new FuncDataTemplate<object>((item, scope) =>
        {
            var button = new Button
            {
                // Replace text content with an icon
                Content = new PathIcon
                {
                    Data = Geometry.Parse("M19,4H15.5L14.5,3H9.5L8.5,4H5V6H19M6,19A2,2 0 0,0 8,21H16A2,2 0 0,0 18,19V7H6V19Z"),  // Trash bin icon path
                    Width = 15,  // Adjust size to fit the small button
                    Height = 15
                },
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                Background = Brushes.Transparent,
                Height = 20,  // Smaller height to reduce row height
                Width = 20,  // Fixed width to prevent stretching, matching height for square shape
                FontSize = 10,  // Smaller font
                Padding = new Avalonia.Thickness(0),  // Reduced padding
                Margin = new Avalonia.Thickness(0)  // Reduced margin
            };

            // Handle the button click
            button.Click += async (s, e) =>
            {
                if (item is ModuleDimensions moduleItem)
                {
                    await ViewModel.DeleteSelectedItemAsync(moduleItem);
                }
            };

            return button;
        });

        // Create the template column
        var actionColumn = new DataGridTemplateColumn
        {
            Header = "",  // Column header
            MaxWidth = 40,  // Limit max width to prevent excessive stretching
            CellTemplate = buttonTemplate,
            CanUserSort = false,  // Disable sorting if not needed
            CanUserResize = false,  // Disable resizing if not needed
            DisplayIndex = 0 // Always first column
        };

        // Add the column to the DataGrid
        ModulesDataGrid.Columns.Add(actionColumn);
    }

    // New method to add the button column
    private void AddActionButtonColumnToSolidDataGrid()
    {
        // Define the cell template with a button
        var buttonTemplate = new FuncDataTemplate<object>((item, scope) =>
        {
            var button = new Button
            {
                // Replace text content with an icon
                Content = new PathIcon
                {
                    Data = Geometry.Parse("M19,4H15.5L14.5,3H9.5L8.5,4H5V6H19M6,19A2,2 0 0,0 8,21H16A2,2 0 0,0 18,19V7H6V19Z"),  // Trash bin icon path
                    Width = 15,  // Adjust size to fit the small button
                    Height = 15
                },
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                Background = Brushes.Transparent,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                Height = 20,
                Width = 20,  // Fixed width to prevent stretching, matching height for square shape
                Padding = new Avalonia.Thickness(0),  // Reduced padding
                Margin = new Avalonia.Thickness(0)  // Reduced margin
            };

            // Handle the button click (replace with your logic)
            button.Click += async (s, e) =>
            {
                if (item is SolidDimensions solidItem)
                {
                    // Example: Call a ViewModel method or perform an action
                    // For instance, populate fields or delete the item
                    await ViewModel.DeleteSelectedItemAsync(solidItem);
                    // Or open an edit dialog, etc.
                }
            };

            return button;
        });

        // Create the template column
        var actionColumn = new DataGridTemplateColumn
        {
            Header = "",  // Column header - empty for icon only
            MaxWidth = 40,  // Limit max width to prevent excessive stretching
            CellTemplate = buttonTemplate,
            CanUserSort = false,  // Disable sorting if not needed
            CanUserResize = false,  // Disable resizing if not needed
            Tag = 0,
            DisplayIndex = 0 // Always first column
        };

        // Add the column to the DataGrid
        SolidDataGrid.Columns.Add(actionColumn);
    }

    // New method to add the button column
    private void AddActionButtonColumnToSolidDataGridImperial()
    {
        // Define the cell template with a button
        var buttonTemplate = new FuncDataTemplate<object>((item, scope) =>
        {
            var button = new Button
            {
                // Replace text content with an icon
                Content = new PathIcon
                {
                    Data = Geometry.Parse("M19,4H15.5L14.5,3H9.5L8.5,4H5V6H19M6,19A2,2 0 0,0 8,21H16A2,2 0 0,0 18,19V7H6V19Z"),  // Trash bin icon path
                    Width = 15,  // Adjust size to fit the small button
                    Height = 15
                },
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,  // Align to the right
                Background = Brushes.Transparent,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                Height = 20,  // Smaller height to reduce row height
                Width = 20,  // Fixed width to prevent stretching, matching height for square shape
                FontSize = 10,  // Smaller font
                Padding = new Avalonia.Thickness(0),  // Reduced padding
                Margin = new Avalonia.Thickness(0)  // Reduced margin
            };


            // Handle the button click (replace with your logic)
            button.Click += async (s, e) =>
            {
                if (item is SolidDimensions solidItem)
                {
                    // Example: Call a ViewModel method or perform an action
                    // For instance, populate fields or delete the item
                    await ViewModel.DeleteSelectedItemAsync(solidItem);
                    // Or open an edit dialog, etc.
                }
            };

            return button;
        });

        // Create the template column
        var actionColumn = new DataGridTemplateColumn
        {
            Header = "",  // Column header - empty for icon only
            MaxWidth = 40,  // Limit max width to prevent excessive stretching
            CellTemplate = buttonTemplate,
            CanUserSort = false,  // Disable sorting if not needed
            CanUserResize = false,  // Disable resizing if not needed
            Tag = 0,
            DisplayIndex = 0 // Always first column
        };

        // Add the column to the DataGrid
        SolidDataGridImperial.Columns.Add(actionColumn);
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
                    Console.WriteLine($"Window Width: {size.Width}");
                    Console.WriteLine($"Window Height: {size.Height}");
                    AdjustLayoutBasedOnWindowWidth(size.Width);

                    // Calculate DataGrid MaxHeight (use 95% of available height)
                    double dataGridMaxHeight = size.Height * 0.93;
                    SetDataGridMaxHeight(dataGridMaxHeight);
                });

            // Set initial layout based on current window width
            AdjustLayoutBasedOnWindowWidth(_parentWindow.ClientSize.Width);
        }
    }

    private void SetDataGridMaxHeight(double maxHeight)
    {
        // Find the DataGrids and set their MaxHeight
        var solidDataGrid = this.FindControl<DataGrid>("SolidDataGrid");
        var solidDataGridImperial = this.FindControl<DataGrid>("SolidDataGridImperial");
        var modulesDataGrid = this.FindControl<DataGrid>("ModulesDataGrid");

        if (solidDataGrid != null)
            solidDataGrid.MaxHeight = maxHeight;

        if (solidDataGridImperial != null)
            solidDataGridImperial.MaxHeight = maxHeight;

        // Set ModulesDataGrid MaxHeight to 62% of SolidDataGrid (62% of window height)
        if (modulesDataGrid != null)
            modulesDataGrid.MaxHeight = maxHeight * 0.62;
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

    private void DataGrid_AutoGeneratingColumnObject(object? sender, DataGridAutoGeneratingColumnEventArgs e)
    {
        NumericDataGridTextColumn.Apply(e);

        // List of columns to exclude from display - Hide Imperial columns for Metric view
        string[] excludedColumns = new[] { "Id", "ModuleDimensionsId", "OpenSCAD_DecimalPlaces", "CreatedAt", "Resolution", "OSCADMethod", "AxisDimensionsId", "AxisOSCADMethod", "Round_r_MM", "Round_r_IN", "Round_h_MM", "Round_h_IN", "ModuleName",
            "Length_IN", "Width_IN", "Height_IN", "Thickness_IN", "XOffset_IN", "YOffset_IN", "ZOffset_IN", "Material", "Radius_IN", "Radius1_IN", "Radius2_IN", "CylinderHeight_IN", "Name", "Volume_IN3", "Name", "Volume_CM3", "SurfaceInvert", "SurfaceCenter", "SurfaceFilePath", "Alpha", "ScaleX", "ScaleY", "ScaleZ", "FontStyle", "ModuleFile", "ObjectDimensionsId"  };

        if (excludedColumns.Contains(e.PropertyName))
        {
            e.Cancel = true;
            return;
        }

        if (ShouldExcludePropertyWithAllZeros(e.PropertyName))
        {
            e.Cancel = true;
            return;
        }

        // Dictionary for custom headers to make them more user-friendly (Metric - abbreviated)
        var columnHeaders = new Dictionary<string, string>
        {
            { "Length_MM", "L (mm)" },
            { "Width_MM", "W (mm)" },
            { "Height_MM", "H (mm)" },
            { "Thickness_MM", "T (mm)" },
            { "Radius_MM", "R (mm)" },
            { "Radius1_MM", "R1 (mm)" },
            { "Radius2_MM", "R2 (mm)" },
            { "CylinderHeight_MM", "Cyl H (mm)" },
            { "XOffset_MM", "X (mm)" },
            { "YOffset_MM", "Y (mm)" },
            { "ZOffset_MM", "Z (mm)" },
            { "SolidType", "Solid Type" },
            { "XRotate", "X°" },
            { "YRotate", "Y°" },
            { "ZRotate", "Z°" },
            { "OperationType", "Apply To" },
            { "Description", "Description" },
            { "ModuleName", "Module Name" },
            { "ModuleColor", "Color" },
            { "Volume_CM3", "V (cm³)" },
            { "Layer", "L" },
            { "ScaleX", "scX" },
            { "ScaleY", "scY" },
            { "ScaleZ", "scZ" },
            { "FontStyle", "Font Style"},
            { "TextVAlign","V Align"},
            { "TextHAlign","H Align"},
            { "TextContent","Content"},
            { "TextSize","Size"},
            { "ShapeName", "Poly Shape" },
            { "LanguageInput","Lang" },
            { "SurfaceFilePath","File Path"},
            { "SurfaceInvert","Invert"},
            { "SurfaceCenter","Center"},
            { "Alpha","Alpha"},
            { "TextDirection","Dir"},
            { "ObjectDimensionsId", "Obj_Id"}
        };

        if (columnHeaders.TryGetValue(e.PropertyName, out var header))
        {
            e.Column.Header = header;
        }

        // Set FontSize to 9 for all columns
        if (e.Column is DataGridTextColumn textColumn)
        {
            textColumn.FontSize = 12;
        }

        ConfigureSolidColumnOrder(SolidDataGrid, e);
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

    private void DataGrid_AutoGeneratingColumnObjectImperial(object? sender, DataGridAutoGeneratingColumnEventArgs e)
    {
        NumericDataGridTextColumn.Apply(e);

        // List of columns to exclude from display - Hide Metric columns for Imperial view
        var excludedColumns = new[] { "Id", "ModuleDimensionsId", "OpenSCAD_DecimalPlaces", "CreatedAt", "Resolution", "OSCADMethod", "AxisDimensionsId", "AxisOSCADMethod", "Round_r_MM", "Round_r_IN", "Round_h_MM", "Round_h_IN", "SurfaceInvert", "SurfaceCenter", "SurfaceFilePath", "Length_MM", "Width_MM", "Height_MM", "Thickness_MM", "XOffset_MM", "YOffset_MM", "ZOffset_MM", "Material", "Radius_MM", "Radius1_MM", "Radius2_MM", "CylinderHeight_MM", "Name", "Volume_CM3", "ModuleName", "Name", "Volume_IN3", "Volume_CM3", "Alpha", "ScaleX", "ScaleY", "ScaleZ", "FontStyle", "ModuleFile", "ObjectDimensionsId" };

        if (excludedColumns.Contains(e.PropertyName))
        {
            e.Cancel = true;
            return;
        }

        if (ShouldExcludePropertyWithAllZeros(e.PropertyName))
        {
            e.Cancel = true;
            return;
        }

        // Dictionary for custom headers to make them more user-friendly (Imperial - abbreviated)
        var columnHeaders = new Dictionary<string, string>
        {
            { "Length_IN", "L (in)" },
            { "Width_IN", "W (in)" },
            { "Height_IN", "H (in)" },
            { "Thickness_IN", "T (in)" },
            { "Radius_IN", "R (in)" },
            { "Radius1_IN", "R1 (in)" },
            { "Radius2_IN", "R2 (in)" },
            { "CylinderHeight_IN", "Cyl H (in)" },
            { "XOffset_IN", "X (in)" },
            { "YOffset_IN", "Y (in)" },
            { "ZOffset_IN", "Z (in)" },
            { "XRotate", "X°" },
            { "YRotate", "Y°" },
            { "ZRotate", "Z°" },
            { "OperationType", "Apply To" },
            { "Description", "Description" },
            { "SolidType", "Solid Type" },
            { "ModuleName", "Module Name" },
            { "ModuleColor", "Color" },
            { "Volume_IN3", "V (in³)" },
            { "Layer", "L" },
            { "ShapeName", "Poly Shape" },
            { "ScaleX", "scX" },
            { "ScaleY", "scY" },
            { "ScaleZ", "scZ" },
            { "FontStyle", "Font Style"},
            { "TextVAlign","V Align"},
            { "TextHAlign","H Align"},
            { "TextContent","Content"},
            { "TextSize","Size"},
            { "LanguageInput","Lang" },
            { "SurfaceFilePath","File Path"},
            { "SurfaceInvert","Invert"},
            { "SurfaceCenter","Center"},
            { "Alpha","Alpha"},
            { "TextDirection","Dir"},
            { "ObjectDimensionsId", "Obj_Id"}
        };

        if (columnHeaders.TryGetValue(e.PropertyName, out var header))
        {
            e.Column.Header = header;
        }

        // Set FontSize to 9 for all columns
        if (e.Column is DataGridTextColumn textColumn)
        {
            textColumn.FontSize = 12;
        }

        ConfigureSolidColumnOrder(SolidDataGridImperial, e);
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