using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;

namespace Dashboard;

public partial class CarlaLibViewModel : ObservableObject
{
    public bool IsAvailable => _client.IsAvailable;
    
    public ObservableCollection<string> Maps { get; } = [];
    public ObservableCollection<string> WeatherPresets { get; } = [];

    [ObservableProperty]
    public partial string? Map { get; set; } = null;
    [ObservableProperty]
    public partial string? WeatherPreset { get; set; } = null;

    public CarlaLibViewModel(GrpcClients.CarlaLibClient carlaLibClient)
    {
        _client = carlaLibClient;
        _client.AvailabilityChanged += (s, e) =>
        {
            OnPropertyChanged(nameof(IsAvailable));

            foreach (var item in _client.Maps)
                Maps.Add(item);
            foreach (var item in _client.WeatherPresets)
                WeatherPresets.Add(item);
        };
    }

    #region Internal

    readonly GrpcClients.CarlaLibClient _client;

    #endregion
}
