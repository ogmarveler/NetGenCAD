using NetGenCAD.UI.Services;
using ReactiveUI;

namespace NetGenCAD.UI.ViewModels
{
    public class ShapeViewModel : ReactiveObject
    {
        public ShapeViewModel(WindowSizeService windowSize) => WindowSize = windowSize;

        public WindowSizeService WindowSize { get; }
    }
}