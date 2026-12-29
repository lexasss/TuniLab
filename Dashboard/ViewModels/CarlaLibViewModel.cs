using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Windows.Threading;

namespace Dashboard;

public partial class CarlaLibViewModel : ObservableObject
{
    public bool IsAvailable => _client.IsAvailable;
    public bool IsConnected => _client.IsConnected;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ConnectButtonContent))]
    public partial bool IsConnecting { get; set; } = false;
    public string ConnectButtonContent => IsConnecting
        ? "Connecting..."
        : (IsConnected
            ? "Connected"
            : "Connect");

    public string? PythonDllPath { get; set; } = 
        Environment.GetEnvironmentVariable("CARLA_PYTHON_DLL", EnvironmentVariableTarget.User);
    public string? CarlaEggPath { get; set; } = 
        Environment.GetEnvironmentVariable("CARLA_EGG", EnvironmentVariableTarget.User);

    [ObservableProperty]
    public partial string Data { get; set; } = string.Empty;

    public ObservableCollection<string> Maps { get; } = [];
    public ObservableCollection<string> WeatherPresets { get; } = [];
    public ObservableCollection<GrpcClients.CarlaLibClient.ActorName> CarModels { get; } = [];

    [ObservableProperty]
    public partial string? Map { get; set; } = null;
    [ObservableProperty]
    public partial string? WeatherPreset { get; set; } = null;
    [ObservableProperty]
    public partial GrpcClients.CarlaLibClient.ActorName? CarModel { get; set; } = null;
    [ObservableProperty]
    public partial int CarDistance { get; set; } = 20;
    [ObservableProperty]
    public partial CarlaLib.Lane CarLane { get; set; } = CarlaLib.Lane.Same;

    [ObservableProperty]
    public partial string Info { get; set; } = string.Empty;

    public CarlaLibViewModel(GrpcClients.CarlaLibClient carlaLibClient)
    {
        var dispatcher = Dispatcher.CurrentDispatcher;

        _client = carlaLibClient;
        _client.AvailabilityChanged += (s, e) =>
        {
            OnPropertyChanged(nameof(IsAvailable));
        };
        _client.ConnectionChanged += async (s, e) =>    // handler execution must be disconnected from the event caller
        {
            OnPropertyChanged(nameof(IsConnected));
            Info = IsConnected ? "OK" : "failed";

            IsConnecting = false;

            if (IsConnected)
            {
                await Task.Delay(10);
                dispatcher.Invoke(() =>
                {
                    foreach (var item in _client.Maps)
                        Maps.Add(item);
                    foreach (var item in _client.WeatherPresets)
                        WeatherPresets.Add(item);
                    foreach (var item in _client.GetActorNames(CarlaLib.ActorType.Cars))
                        CarModels.Add(item);

                    Map = _client.GetMap();
                });
            }
        };
    }

    #region Internal

    readonly GrpcClients.CarlaLibClient _client;

    [RelayCommand]
    private void Connect()
    {
        IsConnecting = true;

        _client.Connect(PythonDllPath, CarlaEggPath);
    }

    [RelayCommand]
    private void Spawn()
    {
        if (CarModel == null)
            return;

        Info = string.Empty;
        bool wasSpawned = _client.Spawn(CarModel.Id, CarDistance, CarLane);
        Info = wasSpawned ? "OK" : "failed";
    }

    [RelayCommand]
    private void DestroyAllSpawnedCars()
    {
        _client.DestroySpawnedObjects();
    }

    partial void OnMapChanged(string? value)
    {
        if (!string.IsNullOrEmpty(value))
            _client.SetMap(value);
    }

    partial void OnWeatherPresetChanged(string? value)
    {
        if (!string.IsNullOrEmpty(value))
            _client.SetWeatherPreset(value);
    }

    #endregion
}
