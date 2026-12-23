using NetGenCAD.Core.Interfaces;
using NetGenCAD.Core.Utility;
using NetGenCAD.Designer.Utility;
using NetGenCAD.UI.Services;
using ReactiveUI;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Security;
using System.Threading.Tasks;
using System.Windows.Input;

namespace NetGenCAD.UI.ViewModels
{
    public class MainViewModel : ReactiveObject
    {
        private bool _isHierarchyModalOpen;
        private bool _isRendererErrorOpen;
        private string _hierarchyText = string.Empty;
        private string _rendererError = string.Empty;
        private readonly IScadPathProvider _pathProvider;
        private readonly string? _rendererPath;

        [RequiresUnreferencedCode("ReactiveCommand.Create may require unreferenced code.")]
        [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Matches the application's existing ReactiveCommand usage.")]
        public MainViewModel(WindowSizeService windowSize, IScadPathProvider pathProvider)
        {
            WindowSize = windowSize;
            _pathProvider = pathProvider;
            _rendererPath = ScadFileOperations.GetInstalledOpenScadPath();
            OpenRendererCommand = ReactiveCommand.Create(OpenRenderer);
            ShowHierarchyCommand = ReactiveCommand.CreateFromTask(ShowHierarchyAsync);
        }

        private void OpenRenderer()
        {
            try
            {
                if (_rendererPath == null)
                    throw new InvalidOperationException("OpenSCAD was not found. Install it and restart NetGenCAD.");

                using var process = Process.Start(new ProcessStartInfo { FileName = _rendererPath, UseShellExecute = false });
                if (process == null)
                    throw new InvalidOperationException("The renderer process could not be started.");
            }
            catch (Exception ex) when (ex is Win32Exception or IOException or UnauthorizedAccessException or InvalidOperationException or SecurityException)
            {
                RendererError = $"Unable to open the renderer: {ex.Message}";
                IsRendererErrorOpen = true;
            }
        }

        private async Task ShowHierarchyAsync()
        {
            HierarchyText = "Loading folder hierarchy...";
            IsHierarchyModalOpen = true;
            try
            {
                HierarchyText = await Task.Run(() => FolderHierarchy.GetHierarchy(_pathProvider.ScadPath));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
            {
                HierarchyText = $"Unable to read folder hierarchy: {ex.Message}";
            }
        }

        public WindowSizeService WindowSize { get; }
        public bool CanOpenRenderer => _rendererPath != null;
        public ICommand OpenRendererCommand { get; }
        public ICommand ShowHierarchyCommand { get; }
        public string RendererError
        {
            get => _rendererError;
            private set => this.RaiseAndSetIfChanged(ref _rendererError, value);
        }
        public bool IsRendererErrorOpen
        {
            get => _isRendererErrorOpen;
            set => this.RaiseAndSetIfChanged(ref _isRendererErrorOpen, value);
        }
        public string HierarchyText
        {
            get => _hierarchyText;
            private set => this.RaiseAndSetIfChanged(ref _hierarchyText, value);
        }
        public bool IsHierarchyModalOpen
        {
            get => _isHierarchyModalOpen;
            set => this.RaiseAndSetIfChanged(ref _isHierarchyModalOpen, value);
        }

        public double RowDiagramSpacing { get; } = 70;
        public double ColumnDiagramSpacing { get; } = 35; 
    }
}