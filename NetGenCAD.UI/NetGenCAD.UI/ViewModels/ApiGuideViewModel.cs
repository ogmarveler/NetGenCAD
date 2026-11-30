using NetGenCAD.UI.Services;
using ReactiveUI;

namespace NetGenCAD.UI.ViewModels
{
    public class ApiGuideViewModel : ReactiveObject
    {
        public ApiGuideViewModel(WindowSizeService windowSize) => WindowSize = windowSize;

        public WindowSizeService WindowSize { get; }
    }
}