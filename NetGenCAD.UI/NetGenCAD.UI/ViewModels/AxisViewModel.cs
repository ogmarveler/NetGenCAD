using NetGenCAD.UI.Services;
using ReactiveUI;

namespace NetGenCAD.UI.ViewModels
{
    public class AxisViewModel : ReactiveObject
    {
        public AxisViewModel(WindowSizeService windowSize) => WindowSize = windowSize;

        public WindowSizeService WindowSize { get; }
    }
}