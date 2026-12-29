using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Microsoft.Extensions.Options;
using System.Text.RegularExpressions;

namespace GrpcClients;

public sealed class CarlaLibClient :
    Client<CarlaLib.Dispatcher.DispatcherClient, CarlaLib.Event>
{
    public record ActorName(string Name, string Id);

    public event EventHandler<bool>? ConnectionChanged;

    public bool IsConnected => _isConnected;
    public string[] Maps
    {
        get
        {
            if (!_isConnected)
                return [];

            var maps = _client.GetMaps(new Empty());
            return maps.Items.ToArray();
        }
    }
    public string[] WeatherPresets
    {
        get
        {
            if (!_isConnected)
                return [];

            var wps = _client.GetWeatherPresets(new Empty());
            return wps.Items.ToArray().Select(item =>
            {
                return Regex.Replace(
                    item.ToString() ?? "",
                    "(?<=[^A-Z])([A-Z])", " $1",
                    RegexOptions.Compiled
                ).Trim();
            }).ToArray();
        }
    }

    public CarlaLibClient(IOptions<GrpcSettings> appSettings)
        : base(appSettings, (int)Common.Ports.CarlaLib)
    {
        _client = new CarlaLib.Dispatcher.DispatcherClient(_channel);
    }

    public override void Dispose()
    {
        _eventsCall?.Dispose();

        base.Dispose();
    }

    public ActorName[] GetActorNames(CarlaLib.ActorType type)
    {
        if (!_isConnected)
            return [];

        var actorNames = _client.GetBlueprintNames(new CarlaLib.ActorRequest() { Type = type });
        return actorNames.Items
            .Select(item =>
            {
                var p = item.Split('.');
                var brand = p[1].ToUpper()[0] + p[1][1..];
                List<string> modelParts = [];
                p = p[2].Split('_');
                foreach (var v in p)
                    modelParts.Add(v.ToUpper()[0] + v[1..]);
                var model = string.Join(' ', modelParts);
                return new ActorName($"{brand} {model}", item);
            })
            .ToArray();
    }

    public void Connect(
        string? pythonDllPath = null,
        string? carlaEggPath = null,
        string ip = "localhost",
        int port = 2000)
    {
        var config = new CarlaLib.Config()
        {
            PythonDllPath = pythonDllPath ?? string.Empty,
            CarlaEggPath = carlaEggPath ?? string.Empty,
            Ip = ip,
            Port = port
        };
        _client.ConfigureAsync(config);
    }

    public string GetMap()
    {
        if (!_isConnected)
            return string.Empty;

        return _client.GetMap(new Empty()).Value;
    }

    public void SetMap(string map) 
    {
        if (!_isConnected)
            return;

        _client.SetMapAsync(new Common.String(map));
    }

    public bool SetWeatherPreset(string name) 
    {
        if (!_isConnected)
            return false;

        name = name.Replace(" ", string.Empty);
        return _client.SetWeatherPreset(new Common.String(name)).Value;
    }

    public bool Spawn(string name, float distance, CarlaLib.Lane lane, bool enableAutopilot = true)
    {
        if (!_isConnected)
            return false;

        var request = new CarlaLib.SpawningVehiclesAtEgoCar() { 
            EnableAutopilot = enableAutopilot
        };
        request.Items.Add(new CarlaLib.SpawningVehicleAtEgoCar() { 
            BlueprintName = name,
            Distance = distance,
            Lane = lane
        });
        var results = _client.SpawnAtEgoCar(request);
        return results.Items.Count > 0 && results.Items[0] > 0;
    }

    public void DestroySpawnedObjects(IReadOnlyList<int>? ids = null)
    {
        if (!_isConnected)
            return;

        var request = new CarlaLib.IntArray();
        if (ids != null)
            request.Items.AddRange(ids);
        _client.DestroySpawnedObjects(request);
    }

    #region Internal

    protected override void Initialize()
    {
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
                _isConnected = evt.IsConnected;
                ConnectionChanged?.Invoke(this, evt.IsConnected);
                break;
            default:
                return false;
        }

        return true;
    }

    #endregion
}