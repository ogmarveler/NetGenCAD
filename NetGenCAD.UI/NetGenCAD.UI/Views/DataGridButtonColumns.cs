using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using System;
using System.Threading.Tasks;

namespace NetGenCAD.UI.Views;

/// <summary>
/// Icon button columns shared by the DataGrids. Icon geometries are parsed once instead of once per realized cell.
/// Pure Avalonia types only, so it is identical on Windows, Linux (X11/framebuffer) and ARM64.
/// </summary>
internal static class DataGridButtonColumns
{
    private static readonly Geometry TrashIcon = Geometry.Parse("M19,4H15.5L14.5,3H9.5L8.5,4H5V6H19M6,19A2,2 0 0,0 8,21H16A2,2 0 0,0 18,19V7H6V19Z");
    private static readonly Geometry ClipboardIcon = Geometry.Parse("M19,3H14.82C14.4,1.84 13.3,1 12,1C10.7,1 9.6,1.84 9.18,3H5A2,2 0 0,0 3,5V19A2,2 0 0,0 5,21H19A2,2 0 0,0 21,19V5A2,2 0 0,0 19,3M12,3A1,1 0 0,1 13,4A1,1 0 0,1 12,5A1,1 0 0,1 11,4A1,1 0 0,1 12,3M7,7H17V5H19V19H5V5H7V7M17,11H7V9H17V11M15,15H7V13H15V15Z");

    /// <summary>Trash button column, first in the grid. <paramref name="wide"/> selects the larger 40x28 button used by the axes grids.</summary>
    public static DataGridTemplateColumn Delete<T>(Func<T, Task> onDelete, object? tag = null, bool wide = false) where T : class
        => Create(TrashIcon, onDelete, wide, tag, displayIndex: 0);

    /// <summary>Clipboard button column, second in the grid.</summary>
    public static DataGridTemplateColumn View<T>(Action<T> onView, object? tag = null) where T : class
        => Create<T>(ClipboardIcon, item => { onView(item); return Task.CompletedTask; }, wide: true, tag, displayIndex: 1);

    private static DataGridTemplateColumn Create<T>(Geometry icon, Func<T, Task> onClick, bool wide, object? tag, int displayIndex) where T : class
    {
        var column = new DataGridTemplateColumn
        {
            Header = "",
            CellTemplate = new FuncDataTemplate<object>((item, _) =>
            {
                var button = CreateButton(icon, wide);
                button.Click += async (_, _) =>
                {
                    if (item is T typed)
                        await onClick(typed);
                };
                return button;
            }),
            CanUserSort = false,
            CanUserResize = false,
            Tag = tag,
            DisplayIndex = displayIndex
        };

        if (wide)
            column.Width = new DataGridLength(40);
        else
            column.MaxWidth = 40;

        return column;
    }

    private static Button CreateButton(Geometry icon, bool wide)
    {
        var button = new Button
        {
            Content = new PathIcon { Data = icon, Width = 15, Height = 15 },
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Background = Brushes.Transparent
        };

        if (wide)
        {
            button.HorizontalContentAlignment = HorizontalAlignment.Center;
            button.VerticalContentAlignment = VerticalAlignment.Center;
            button.Padding = new Thickness(4);
            button.MinWidth = 40;
            button.Height = 28;
        }
        else
        {
            button.Width = 20;
            button.Height = 20;
            button.Padding = new Thickness(0);
            button.Margin = new Thickness(0);
        }

        return button;
    }
}
