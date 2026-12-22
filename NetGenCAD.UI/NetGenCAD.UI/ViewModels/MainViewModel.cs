using NetGenCAD.Core.Interfaces;
using NetGenCAD.Core.Utility;
using NetGenCAD.UI.Services;
using ReactiveUI;
using System;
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
        private string _hierarchyText = string.Empty;
        private readonly IScadPathProvider _pathProvider;

        [RequiresUnreferencedCode("ReactiveCommand.Create may require unreferenced code.")]
        [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Matches the application's existing ReactiveCommand usage.")]
        public MainViewModel(WindowSizeService windowSize, IScadPathProvider pathProvider)
        {
            WindowSize = windowSize;
            _pathProvider = pathProvider;
            ShowHierarchyCommand = ReactiveCommand.CreateFromTask(ShowHierarchyAsync);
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
        public ICommand ShowHierarchyCommand { get; }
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