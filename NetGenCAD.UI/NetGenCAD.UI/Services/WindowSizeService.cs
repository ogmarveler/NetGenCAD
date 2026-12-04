using Avalonia;
using Avalonia.Controls;
using ReactiveUI;
using System;

namespace NetGenCAD.UI.Services
{
    public class WindowSizeService : ReactiveObject
    {
        private const double CompactThreshold = 1400;
        private const double MaxContentWidth = 1200;
        private const double HorizontalPadding = 60;

        private double _windowWidth = 1920;
        private double _contentWidth = MaxContentWidth;
        private bool _isCompact;

        public double WindowWidth { get => _windowWidth; private set => this.RaiseAndSetIfChanged(ref _windowWidth, value); }
        public double ContentWidth { get => _contentWidth; private set => this.RaiseAndSetIfChanged(ref _contentWidth, value); }
        public bool IsCompact { get => _isCompact; private set => this.RaiseAndSetIfChanged(ref _isCompact, value); }

        public IDisposable Attach(Window window)
        {
            Update(window.ClientSize.Width);
            return window.GetObservable(TopLevel.ClientSizeProperty).Subscribe(size => Update(size.Width));
        }

        private void Update(double width)
        {
            WindowWidth = width;
            IsCompact = width < CompactThreshold;
            ContentWidth = Math.Max(0, Math.Min(MaxContentWidth, width - HorizontalPadding));
        }
    }
}