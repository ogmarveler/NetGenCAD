using Avalonia.Controls;
using Microsoft.Extensions.DependencyInjection;
using NetGenCAD.Core.Interfaces;
using NetGenCAD.Designer.Utility;
using NetGenCAD.UI.Services;
using NetGenCAD.UI.ViewModels;
using System;
using System.Threading.Tasks;

namespace NetGenCAD.UI.Views
{
    public partial class MainWindow : Window
    {
        private IDisposable? _sizeSub;

        public MainWindow()
        {
            InitializeComponent();
            this.WindowState = WindowState.Maximized;
            _sizeSub = App.Services!.GetRequiredService<WindowSizeService>().Attach(this);
            Closed += (_, _) => _sizeSub?.Dispose();
            DataContext = App.Services!.GetRequiredService<MainWindowViewModel>();
        }

        public static async Task OpenFolderAsync()
        {
            var scadPath = App.Services!.GetRequiredService<IScadPathProvider>().ScadPath;

            await ScadFileOperations.OpenFolderAsync(scadPath);
        }
    }
}