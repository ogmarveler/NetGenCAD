using NetGenCAD.UI.Services;
using ReactiveUI;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Input;

namespace NetGenCAD.UI.ViewModels
{
    public class MainViewModel : ReactiveObject
    {
        private bool _isHierarchyModalOpen;

        [RequiresUnreferencedCode("ReactiveCommand.Create may require unreferenced code.")]
        [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Matches the application's existing ReactiveCommand usage.")]
        public MainViewModel(WindowSizeService windowSize)
        {
            WindowSize = windowSize;
            ShowHierarchyCommand = ReactiveCommand.Create(() => IsHierarchyModalOpen = true);
        }

        public WindowSizeService WindowSize { get; }
        public ICommand ShowHierarchyCommand { get; }
        public bool IsHierarchyModalOpen
        {
            get => _isHierarchyModalOpen;
            set => this.RaiseAndSetIfChanged(ref _isHierarchyModalOpen, value);
        }

        public double RowDiagramSpacing { get; } = 70;
        public double ColumnDiagramSpacing { get; } = 35; 
    }
}