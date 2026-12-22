using NetGenCAD.UI.Services;
using ReactiveUI;

namespace NetGenCAD.UI.ViewModels
{
    public class GuideViewModel : ReactiveObject
    {
        public GuideViewModel(WindowSizeService windowSize) => WindowSize = windowSize;

        public WindowSizeService WindowSize { get; }
    }
}
