using Avalonia.Controls;
using Avalonia.Platform;
using Microsoft.Extensions.DependencyInjection;
using NetGenCAD.UI.ViewModels;
using ReactiveUI;
using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Threading.Tasks;

namespace NetGenCAD.UI.Views;

public partial class GuideView : UserControl
{
    public GuideView()
    {
        InitializeComponent();
        DataContext = App.Services!.GetRequiredService<GuideViewModel>();
    }

    // The ReactiveCommand.Create warnings are suppressed here, as in the other ReactiveCommand call sites in this app
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Matches the application's existing ReactiveCommand usage.")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Matches the application's existing ReactiveCommand usage.")]
    public async void LoadGuide(string avaloniaResourcePath)
    {
        try
        {
            using var stream = AssetLoader.Open(new Uri(avaloniaResourcePath));
            using var reader = new StreamReader(stream);
            MarkdownView.Markdown = await reader.ReadToEndAsync();
            MarkdownView.Plugins.HyperlinkCommand = ReactiveCommand.CreateFromTask<string>(OpenLinkAsync);
        }
        catch (Exception ex)
        {
            MarkdownView.Markdown = $"**Error loading Markdown file:** {ex.Message}";
        }
    }

    // Launcher is the platform abstraction (Windows, Linux desktop, macOS). On targets with no handler, e.g. LinuxFramebuffer, it does nothing instead of throwing.
    private async Task OpenLinkAsync(string url)
    {
        try
        {
            if (TopLevel.GetTopLevel(this)?.Launcher is { } launcher && Uri.TryCreate(url, UriKind.Absolute, out var uri))
                await launcher.LaunchUriAsync(uri);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Could not open link '{url}': {ex.Message}");
        }
    }
}
