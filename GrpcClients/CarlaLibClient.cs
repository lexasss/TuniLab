using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Microsoft.Extensions.Options;

namespace GrpcClients;

public sealed class CarlaLibClient :
    Client<CarlaLib.Dispatcher.DispatcherClient, CarlaLib.Event>
{
    public event EventHandler<bool>? ConnectionChanged;

    public string[] Maps
    {
        get
        {
            if (!_isAvailable)
                return [];

            var maps = _client.GetMaps(new Empty());
            return maps.Items.ToArray();
        }
    }

    public string[] WeatherPresets
    {
        get
        {
            if (!_isAvailable)
                return [];

            var wps = _client.GetWeatherPresets(new Empty());
            return wps.Items.ToArray();
        }
    }

    public CarlaLibClient(IOptions<GrpcSettings> appSettings,
        string? pythonDllPath = null,
        string? carlaEggPath = null,
        string ip = "localhost",
        int port = 2000)
        : base(appSettings, (int)Common.Ports.CarlaLib)
    {
        _client = new CarlaLib.Dispatcher.DispatcherClient(_channel);
        _config = new CarlaLib.Config() {
            PythonDllPath = pythonDllPath,
            CarlaEggPath = carlaEggPath,
            Ip = ip,
            Port = port
        };
    }

    public override void Dispose()
    {
        _eventsCall?.Dispose();

        base.Dispose();
    }

    public bool SetMap(string map) 
    {
        if (!_isAvailable)
            return false;

        return _client.SetMap(new Common.String(map)).Value;
    }

    public bool SetWeatherPreset(string name) 
    {
        if (!_isAvailable)
            return false;

        return _client.SetWeatherPreset(new Common.String(name)).Value;
    }

    #region Internal

    CarlaLib.Config _config;

    protected override void Initialize()
    {
        _client.Configure(_config);

        _isAvailable = _client.IsAvailable(new Empty()).Value;

        if (_isAvailable)
        {
            _ = ReadEvents();
        }
    }

    protected override IAsyncStreamReader<CarlaLib.Event> GetEventStream()
    {
        _eventsCall = _client.ReadEvents(new Empty());
        return _eventsCall.ResponseStream;
    }

    protected override bool HandleEvent(CarlaLib.Event evt)
    {
        switch (evt.ValueCase)
        {
            case CarlaLib.Event.ValueOneofCase.IsConnected:
                ConnectionChanged?.Invoke(this, evt.IsConnected);
                break;
            default:
                return false;
        }

        return true;
    }

    #endregion
}