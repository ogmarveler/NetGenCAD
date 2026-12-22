using Avalonia;
using Avalonia.Markup.Xaml;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using NetGenCAD.Core.Interfaces;
using NetGenCAD.Core.Models;
using NetGenCAD.Designer.Api.Grpc.Protobuf;
using NetGenCAD.Designer.Api.Services;
using NetGenCAD.UI;
using NetGenCAD.UI.Services;
using NetGenCAD.UI.ViewModels;
using NetGenCAD.UI.Views;
using ReactiveUI.Avalonia;
using ReactiveUI.Avalonia.Splat; // Autofac, DryIoc, Ninject, Microsoft.Extensions.DependencyInjection integrations
using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;

#pragma warning disable IDE0130 // Namespace does not match folder structure
namespace NetGenCAD
#pragma warning restore IDE0130 // Namespace does not match folder structure
{
    [RequiresUnreferencedCode("MainWindowViewModel uses reflection or dynamic code that may be trimmed.")]
    internal sealed class Program
    {
        [STAThread]
        [UnconditionalSuppressMessage("AOT", "IL3050:Calling members annotated with 'RequiresDynamicCodeAttribute' may break functionality when AOT compiling.", Justification = "<Pending>")]
        public static void Main(string[] args)
        {
            var rid = GetRuntimeIdentifier(); // e.g., "win-x64"
            var scadPath = GetScadPath();
            InitializeScadDirectory(Path.Combine(AppContext.BaseDirectory, "Scad"), scadPath);
            InitializeDatabase(Path.Combine(AppContext.BaseDirectory, "Data", "netgencad.db"), GetDbPath());
            Directory.SetCurrentDirectory(Path.GetDirectoryName(scadPath)!);

            BuildAvaloniaApp(rid).StartWithClassicDesktopLifetime(args, shutdownMode: Avalonia.Controls.ShutdownMode.OnMainWindowClose);
        }

        [RequiresUnreferencedCode("MainWindowViewModel uses reflection or dynamic code that may be trimmed.")]
        [RequiresDynamicCode("Calls ReactiveUI.Avalonia.AppBuilderExtensions.extension(Avalonia.AppBuilder).RegisterReactiveUIViewsFromEntryAssembly()")]
        // Avalonia configuration, don't remove; also used by visual designer.
        public static AppBuilder BuildAvaloniaApp(string rid)
            => AppBuilder.Configure<App>()
            .UseSkia() // Skia rendering
            .UsePlatformDetect() // Auto-selects platform
            .With(new SkiaOptions()) // Limit GPU memory usage
            .With(new Win32PlatformOptions { RenderingMode = [Win32RenderingMode.AngleEgl, Win32RenderingMode.Wgl, Win32RenderingMode.Software] }) // Enable GPU on Windows
            .WithInterFont() // Use Inter font by default
            .UseReactiveUIWithMicrosoftDependencyResolver(
            services =>
            {
                // Register dbPath as a singleton
                services.AddSingleton(provider =>
                {
                    var dbPath = GetDbPath();
                    return dbPath;
                });

                // Register in Program.cs
                services.AddSingleton<IScadPathProvider>(provider =>
                {
                    var scadPath = GetScadPath(); // Your method to get the path
                    return new ScadPathProvider(scadPath);
                });

                // Singleton SqliteConnection (opened here)
                services.AddSingleton(provider =>
                {
                    var dbPath = provider.GetRequiredService<string>();
                    SqliteConnection.ClearAllPools();
                    var connectionString = new SqliteConnectionStringBuilder
                    {
                        DataSource = dbPath,
                        Mode = SqliteOpenMode.ReadWrite,
                        Cache = SqliteCacheMode.Shared
                    }.ToString();
                    var connection = new SqliteConnection(connectionString);
                    connection.Open(); // Open connection here    
                    return connection;
                });
                services.AddSingleton<MainWindowViewModel>(); // Root VM for MainWindow.axaml embedding
                services.AddSingleton<CreateAxesViewModel>();
                services.AddSingleton<CreateAxesView>();
                services.AddTransient<GuideView>(); // One instance per guide, cached by MainWindowViewModel
                services.AddSingleton<GuideViewModel>();
                services.AddSingleton<ScadObjectView>();
                services.AddSingleton<ScadObjectViewModel>();
                services.AddSingleton<ScadShapeView>();
                services.AddSingleton<ScadShapeViewModel>();
                services.AddSingleton<MainView>();
                services.AddSingleton<MainViewModel>();
                services.AddSingleton<IScrewSizeService, ScrewSizeService>();
                services.AddSingleton<AxesServiceImpl>(); // Register API services for DI
                services.AddSingleton<ObjectScadServiceImpl>();
                services.AddSingleton<ShapeScadServiceImpl>();
                services.AddSingleton<ApiChangeNotifications>();
                services.AddSingleton<App>(); // Avalonia app
                services.AddSingleton<WindowSizeService>();
            },
            withResolver: sp =>
            {
                App.Services = sp; // Set static Services property for DI access throughout app
            },
            withReactiveUIBuilder: rxui =>
            {    
                // Optional ReactiveUI customizations
            })
            .RegisterReactiveUIViewsFromEntryAssembly(); // MVVM framework

        private static string GetRuntimeIdentifier()
        {
            if (OperatingSystem.IsWindows()) return "win-x64"; // Or detect ARM if needed
            throw new PlatformNotSupportedException("Unsupported platform");
        }

        private static string GetApplicationDirectory()
        {
            var processPath = Environment.ProcessPath
                ?? throw new InvalidOperationException("Unable to determine the application executable path.");
            return string.Equals(Path.GetFileNameWithoutExtension(processPath), "dotnet", StringComparison.OrdinalIgnoreCase)
                ? AppContext.BaseDirectory
                : Path.GetDirectoryName(processPath) ?? throw new InvalidOperationException("Unable to determine the application directory.");
        }

        private static string GetScadPath() => Path.Combine(GetApplicationDirectory(), "Scad");

        private static void InitializeScadDirectory(string source, string destination)
        {
            if (!Directory.Exists(source))
                throw new DirectoryNotFoundException($"Bundled SCAD directory not found: {source}");

            if (string.Equals(Path.GetFullPath(source), Path.GetFullPath(destination), StringComparison.OrdinalIgnoreCase))
                return;

            Directory.CreateDirectory(destination);
            var options = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint, IgnoreInaccessible = false };
            foreach (var sourceFile in Directory.EnumerateFiles(source, "*", options))
            {
                var destinationFile = Path.Combine(destination, Path.GetRelativePath(source, sourceFile));
                Directory.CreateDirectory(Path.GetDirectoryName(destinationFile)!);
                if (!File.Exists(destinationFile))
                    File.Copy(sourceFile, destinationFile);
            }
        }

        private static string GetDbPath() => Path.Combine(GetApplicationDirectory(), "Data", "netgencad.db");

        private static void InitializeDatabase(string source, string destination)
        {
            if (File.Exists(destination))
                return;

            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            var temporaryPath = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.Copy(source, temporaryPath);
                File.Move(temporaryPath, destination);
            }
            finally
            {
                if (File.Exists(temporaryPath))
                    File.Delete(temporaryPath);
            }
        }
    }
}
