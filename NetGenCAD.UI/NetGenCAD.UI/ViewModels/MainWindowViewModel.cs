using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using NetGenCAD.UI.Services;
using NetGenCAD.UI.Views;
using ReactiveUI;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using ApiAvailabilityState = NetGenCAD.Core.Utility.EnumHelper.ViewModelEnums.ApiAvailability;

namespace NetGenCAD.UI.ViewModels
{
    public class MainWindowViewModel : ReactiveObject
    {
        // Set MainView as the initial content
        private object? _mainViewContent = App.Services!.GetRequiredService<MainView>();
        private readonly Dictionary<string, GuideView> _guideViews = new();
        private static readonly HttpClient ApiClient = new(new HttpClientHandler { UseProxy = false }) { Timeout = TimeSpan.FromSeconds(2) };
        private readonly DispatcherTimer _apiTimer = new() { Interval = TimeSpan.FromSeconds(60) };
        private CancellationTokenSource? _apiMonitoring;
        private string? _apiHealthToken;
        private bool _apiCheckInProgress;
        private ApiAvailabilityState _apiAvailability = ApiAvailabilityState.Offline;
        private string _apiStatus = "Local API starting";
        private string _selectedApiAddress = LocalApiAddress;


        [RequiresUnreferencedCode("MainWindowViewModel may use code that is not referenced directly and could be trimmed by the linker.")]
        [UnconditionalSuppressMessage("AOT", "IL3050:Calling members annotated with 'RequiresDynamicCodeAttribute' may break functionality when AOT compiling.", Justification = "<Pending>")]
        public MainWindowViewModel()
        {
            MainViewContent = _mainViewContent; // Start with this view
            // Initialize menu commands
            NewAxesCommand = ReactiveCommand.Create(LoadCreateAxesView);
            NewObjectCommand = ReactiveCommand.CreateFromTask(LoadScadObjectView);
            NewShapeCommand = ReactiveCommand.Create(LoadScadShapeView);
            OpenFolderCommand = ReactiveCommand.CreateFromTask(MainWindow.OpenFolderAsync);
            ToggleCommand = ReactiveCommand.Create(ToggleTheme);
            AxisViewCommand = ReactiveCommand.Create(() => LoadGuide("Axis"));
            DesignerViewCommand = ReactiveCommand.Create(() => LoadGuide("Designer"));
            ShapeViewCommand = ReactiveCommand.Create(() => LoadGuide("Shape"));
            MainViewCommand = ReactiveCommand.Create(LoadMainView);
            ApiGuideCommand = ReactiveCommand.Create(() => LoadGuide("Api"));
            CheckApiCommand = ReactiveCommand.CreateFromTask(CheckApiAsync);
            RefreshAllCommand = ReactiveCommand.Create(RefreshFromApiAsync);
            _apiTimer.Tick += async (_, _) => await CheckApiAsync();
        }
         
        public object? MainViewContent { get => _mainViewContent; set => this.RaiseAndSetIfChanged(ref _mainViewContent, value); }
        public static void ToggleTheme() => Application.Current?.RequestedThemeVariant = Application.Current.ActualThemeVariant == ThemeVariant.Light ? ThemeVariant.Dark : ThemeVariant.Light;
        public string Version => "0.2.0";  // NetGenCAD version
        public const string LocalApiAddress = "http://localhost:5000";
        public const string NamedPipeApiAddress = "NetGenCAD.Local";
        public static string UnixSocketApiAddress => Path.Combine(Path.GetTempPath(), "netgencad.socket");
        public IReadOnlyList<string> ApiAddress { get; } = Array.AsReadOnly(new[] { LocalApiAddress, OperatingSystem.IsWindows() ? @"\\.\pipe\" + NamedPipeApiAddress : UnixSocketApiAddress });
        public string SelectedApiAddress
        {
            get => _selectedApiAddress;
            set => this.RaiseAndSetIfChanged(ref _selectedApiAddress, value);
        }
        public ApiAvailabilityState ApiAvailability => _apiAvailability;
        public bool IsApiOnline => _apiAvailability != ApiAvailabilityState.Offline;
        public IBrush ApiStatusBrush => _apiAvailability switch
        {
            ApiAvailabilityState.Local => Brushes.RoyalBlue,
            ApiAvailabilityState.Online => Brushes.ForestGreen,
            _ => Brushes.Firebrick
        };

        public string ApiStatus => _apiStatus;
        public string ApiStatusLabel => _apiAvailability.ToString();

        public void StartApiMonitoring(string healthToken)
        {
            _apiHealthToken = healthToken;
            _apiMonitoring = new CancellationTokenSource();
            _apiTimer.Start();
            _ = CheckApiAsync();
        }

        public void StopApiMonitoring()
        {
            _apiTimer.Stop();
            _apiMonitoring?.Cancel();
            _apiMonitoring?.Dispose();
            _apiMonitoring = null;
            _apiHealthToken = null;
            SetApiUnavailable("Local API stopped");
        }

        public void SetApiUnavailable(string message) => UpdateApiStatus(ApiAvailabilityState.Offline, message);

        private async Task CheckApiAsync()
        {
            if (_apiMonitoring is null || _apiCheckInProgress)
                return;

            var cancellationToken = _apiMonitoring.Token;
            _apiCheckInProgress = true;
            try
            {
                using var response = await ApiClient.GetAsync($"{LocalApiAddress}/health", cancellationToken);
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                if (!cancellationToken.IsCancellationRequested)
                    UpdateApiStatus(response.IsSuccessStatusCode && body == _apiHealthToken ? ApiAvailabilityState.Local : ApiAvailabilityState.Offline,
                        response.IsSuccessStatusCode && body == _apiHealthToken ? "Local API available" : "Local API health check returned an unexpected response");
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
            catch (OperationCanceledException)
            {
                UpdateApiStatus(ApiAvailabilityState.Offline, "Local API health check timed out");
            }
            catch (HttpRequestException exception)
            {
                UpdateApiStatus(ApiAvailabilityState.Offline, $"Local API unreachable: {exception.Message}");
            }
            finally
            {
                _apiCheckInProgress = false;
            }
        }

        private void UpdateApiStatus(ApiAvailabilityState availability, string status)
        {
            if (_apiAvailability != availability || _apiStatus != status)
                Debug.WriteLine(status);
            this.RaiseAndSetIfChanged(ref _apiAvailability, availability, nameof(ApiAvailability));
            this.RaiseAndSetIfChanged(ref _apiStatus, status, nameof(ApiStatus));
            this.RaisePropertyChanged(nameof(IsApiOnline));
            this.RaisePropertyChanged(nameof(ApiStatusBrush));
            this.RaisePropertyChanged(nameof(ApiStatusLabel));
        }

        // SPA - Swap out views
        public void LoadCreateAxesView() => MainViewContent = App.Services!.GetRequiredService<CreateAxesView>();
        public void LoadMainView() => MainViewContent = App.Services!.GetRequiredService<MainView>();
        public void LoadGuide(string name)
        {
            if (!_guideViews.TryGetValue(name, out var view))
            {
                view = App.Services!.GetRequiredService<GuideView>();
                view.LoadGuide($"avares://NetGenCAD.UI/Assets/Guides/{name}.markdown");
                _guideViews[name] = view;
            }
            MainViewContent = view;
        }
        public void LoadScadShapeView()
        {
            App.Services!.GetRequiredService<ScadShapeViewModel>().GetAxesList();  // Refresh Axes List if using singleton or scoped services
            MainViewContent = App.Services!.GetRequiredService<ScadShapeView>();
        }
        public async Task LoadScadObjectView()
        {
            var viewModel = App.Services!.GetRequiredService<ScadObjectViewModel>();
            viewModel.GetAxesList();  // Refresh Axes List if using singleton or scoped services
            MainViewContent = App.Services!.GetRequiredService<ScadObjectView>();
            await viewModel.GetPolyhedronsList(); // Refresh AvailablePolyhedrons List if using singleton
        }

        public async Task RefreshFromApiAsync()
        {
            // Refresh Axes List for all views that depend on it
            await App.Services!.GetRequiredService<CreateAxesViewModel>().GetAxesList();  // Refresh Axes List on Create Axes View
            App.Services!.GetRequiredService<ScadObjectViewModel>().GetAxesList();  // Refresh Axes List on Create Object View
            App.Services!.GetRequiredService<ScadShapeViewModel>().GetAxesList();  // Refresh Axes List on Create Shape View

            // Refresh Objects List for all views that depend on it
            await App.Services!.GetRequiredService<ScadObjectViewModel>().GetDimensionsParts(); // Refresh Object List on Create Object View
        }

        // Menu Commands
        public ICommand NewAxesCommand { get; }
        public ICommand NewObjectCommand { get; }
        public ICommand NewShapeCommand { get; }
        public ICommand OpenFolderCommand { get; }
        public ICommand AxisViewCommand { get; }
        public ICommand DesignerViewCommand { get; }
        public ICommand ShapeViewCommand { get; }
        public ICommand MainViewCommand { get; }
        public ICommand ApiGuideCommand { get; }
        public ICommand CheckApiCommand { get; }
        public ICommand ToggleCommand { get; }
        public ICommand RefreshAllCommand { get; }
    }
}