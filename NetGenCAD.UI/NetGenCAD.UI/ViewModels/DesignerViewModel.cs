using NetGenCAD.UI.Services;
using ReactiveUI;

namespace NetGenCAD.UI.ViewModels
{
    public class DesignerViewModel : ReactiveObject
    {
        public DesignerViewModel(WindowSizeService windowSize) => WindowSize = windowSize;

        public WindowSizeService WindowSize { get; }
    }
}