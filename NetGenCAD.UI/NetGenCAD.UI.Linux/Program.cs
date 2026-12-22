using Avalonia;
using Avalonia.Markup.Xaml;
using NetGenCAD.Core.Interfaces;
using NetGenCAD.Core.Models;
using NetGenCAD.Designer.Api.Services;
using NetGenCAD.UI;
using NetGenCAD.UI.Services;
using NetGenCAD.UI.ViewModels;
using NetGenCAD.UI.Views;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI.Avalonia;
using ReactiveUI.Avalonia.Splat; // Autofac, DryIoc, Ninject, Microsoft.Extensions.DependencyInjection integrations
using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

#pragma warning disable IDE0130 // Namespace does not match folder structure
namespace NetGenCAD
#pragma warning restore IDE0130 // Namespace does not match folder structure
{
    [RequiresUnreferencedCode("MainWindowViewModel uses reflection or dynamic code that may be trimmed.")]
    internal sealed class Program
    {
        [STAThread]
        [RequiresDynamicCode("Calls NetGenCAD.Program.BuildAvaloniaApp(String)")]
#pragma warning disable IL3057 // The use of 'RequiresDynamicCodeAttribute' on entry points is disallowed since the method will be called from outside the visible app.
        public static void Main(string[] args)
#pragma warning restore IL3057 // The use of 'RequiresDynamicCodeAttribute' on entry points is disallowed since the method will be called from outside the visible app.
        {
            var rid = GetRuntimeIdentifier(); // e.g., "linux-x64", "linux-arm64"
            var dataDirectory = GetDataDirectory();
            InitializeDatabase(Path.Combine(dataDirectory, "Data", "netgencad.db"));
            Directory.SetCurrentDirectory(dataDirectory);

            if (args.Contains("--drm")) { SilenceConsole(); BuildAvaloniaApp(rid).StartLinuxDrm(args, "/dev/dri/card1", 1D); }
            else { BuildAvaloniaApp(rid).StartWithClassicDesktopLifetime(args, shutdownMode: Avalonia.Controls.ShutdownMode.OnMainWindowClose); }
        }

        [RequiresUnreferencedCode("MainWindowViewModel uses reflection or dynamic code that may be trimmed.")]
        [RequiresDynamicCode("Calls ReactiveUI.Avalonia.AppBuilderExtensions.extension(Avalonia.AppBuilder).RegisterReactiveUIViewsFromEntryAssembly()")]
        // Avalonia configuration, don't remove; also used by visual designer.
        public static AppBuilder BuildAvaloniaApp(string rid)
            => AppBuilder.Configure<App>()
            .UseSkia() // Skia rendering
            .UsePlatformDetect() // Auto-selects X11, Wayland, etc., on Linux
            .With(new SkiaOptions()) // Limit GPU memory usage
            .With(new X11PlatformOptions { RenderingMode = [X11RenderingMode.Glx, X11RenderingMode.Software], OverlayPopups = true, UseDBusMenu = true, WmClass = AppDomain.CurrentDomain.FriendlyName, }) // Enable GPU on Linux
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
                services.AddSingleton<WindowSizeService>();
                services.AddSingleton<AxesServiceImpl>();
                services.AddSingleton<ObjectScadServiceImpl>();
                services.AddSingleton<ShapeScadServiceImpl>();
                services.AddSingleton<ApiChangeNotifications>();
                services.AddSingleton<App>(); // Avalonia app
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

        private static void SilenceConsole()
        {
            new Thread(() =>
            {
                Console.CursorVisible = false;
                while (true)
                    Console.ReadKey(true);
            })
            { IsBackground = true }.Start();
        }

        private static string GetRuntimeIdentifier()
        {
            if (OperatingSystem.IsLinux())
            {
                if (RuntimeInformation.OSArchitecture == Architecture.Arm64) return "linux-arm64";
                return "linux-x64";
            }
            throw new PlatformNotSupportedException("Unsupported platform");
        }

        private static string GetDataDirectory()
        {
            var directory = Environment.GetEnvironmentVariable("NETGENCAD_DATA_DIR");
            if (string.IsNullOrEmpty(directory))
            {
                var processPath = Environment.ProcessPath
                    ?? throw new InvalidOperationException("Unable to determine the application executable path.");
                return Path.GetFileName(processPath) == "dotnet"
                    ? AppContext.BaseDirectory
                    : Path.GetDirectoryName(processPath) ?? throw new InvalidOperationException("Unable to determine the application directory.");
            }
            if (!Path.IsPathFullyQualified(directory))
                throw new InvalidOperationException("NETGENCAD_DATA_DIR must be an absolute path.");
            return directory;
        }

        private static void InitializeDatabase(string destination)
        {
            if (File.Exists(destination))
                return;

            using var seed = typeof(Program).Assembly.GetManifestResourceStream("NetGenCAD.DatabaseSeed")
                ?? throw new InvalidOperationException("The bundled database seed was not found.");
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            var temporaryPath = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var file = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    seed.CopyTo(file);
                File.Move(temporaryPath, destination);
            }
            finally
            {
                if (File.Exists(temporaryPath))
                    File.Delete(temporaryPath);
            }
        }

        private static string GetScadPath()
        {
            return Path.Combine(GetDataDirectory(), "Scad");
        }

        private static string GetDbPath()
        {
            return Path.Combine(GetDataDirectory(), "Data", "netgencad.db");
        }
    }
}