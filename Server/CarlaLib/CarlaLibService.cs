using Carla.API;
using global::Carla.Extensions;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Microsoft.Extensions.Logging;
using CarlaAPI = global::Carla.API;
using Proto = global::CarlaLib;

namespace Server.CarlaLib;

internal class CarlaLibService :
    Proto.Dispatcher.DispatcherBase,
    IService
{
    public bool IsAvailable() => _isAvailable;

    public CarlaLibService(ILoggerFactory loggerFactory) : base()
    {
        _logger = loggerFactory.CreateLogger("CRLB");

        try
        {
            _isAvailable = true;
            _baseService = new(_logger);
        }
        catch (Exception)
        {
            _logger.LogError("Cannot start the service");
        }
    }

    public async void Dispose()
    {
        _egoCar?.Dispose();
        _library?.Dispose();
        _world?.Dispose();
        _client?.Dispose();
        _baseService?.Dispose();

        GC.SuppressFinalize(this);
    }

    public override Task<Common.Bool> IsAvailable(
        Empty request,
        ServerCallContext context)
    {
        return Common.Awaitable.From(_isAvailable);
    }

    public override Task<Common.Bool> IsConnected(
        Empty request,
        ServerCallContext context)
    {
        return Common.Awaitable.From(_isConnected);
    }

    public override async Task<Empty> Configure(
        Proto.Config config,
        ServerCallContext context)
    {
        if (_client == null)
        {
            var pythonDllPath = config.HasPythonDllPath ? config.PythonDllPath : null;
            var carlaEggPath = config.HasCarlaEggPath ? config.CarlaEggPath : null;

            try
            {
                global::Carla.Runtime.Initialize(pythonDllPath, carlaEggPath);

                var pythonVersion = global::Carla.Runtime.PythonVersion;
                var carlaPythonVersion = global::Carla.Runtime.CarlaPythonVersion;
                var carlaVersion = global::Carla.Runtime.CarlaVersion;

                if (!pythonVersion.StartsWith(carlaPythonVersion))  // does Python version match?
                    throw new Exception(
                        $"Carla requires Python version '{carlaPythonVersion}', " +
                        $"but the runtime was initilized with Python version '{pythonVersion}'");

                _client = new CarlaAPI.Client(
                    config.HasIp ? config.Ip : CARLA_IP,
                    config.HasPort ? config.Port : CARLA_PORT);

                Console.WriteLine($"Using CARLA API `{carlaVersion}` (build {_client.ClientVersion})");  // a connection to Carla will established upon the first API call
                _isAvailable = true;

                _world = _client.World;
                _library = _world.BlueprintLibrary;
                _isConnected = true;
            }
            catch (Exception ex)
            {
                _logger.LogError("CARLA API or Python cannot be initialized: {error}", ex.Message);
            }
        }

        _baseService?.Publish(new Proto.Event()
        {
            IsConnected = _isConnected
        });

        return new Empty();
    }

    public override async Task ReadEvents(
        Empty request,
        IServerStreamWriter<Proto.Event> responseStream,
        ServerCallContext context)
    {
        if (_baseService == null)
            return;

        await _baseService.ReadEvents(request, responseStream, context);
    }

    public override Task<Common.Strings> GetMaps(
        Empty request,
        ServerCallContext context) 
    {
        var result = new Common.Strings();

        if (_isConnected)
        {
            _logger.LogInformation($"Maps found: {string.Join(' ', CleanMapNames)}");
            result.Items.AddRange(CleanMapNames);
        }

        return Task.FromResult(result);
    }

    public override Task<Common.String> GetMap(
        Empty request,
        ServerCallContext context)
    {
        if (_world != null)
            return Common.Awaitable.From(_world.Map.Name.Split('/').Last());
        else
            return Common.Awaitable.EmptyString;
    }

    public override async Task<Common.Bool> SetMap(
        Common.String request,
        ServerCallContext context)
    {
        bool isLoadedAlready = _world?.Map.Name.EndsWith(request.Value) == true;
        var result = new Common.Bool(isLoadedAlready);

        if (_isConnected && 
            _client != null && 
            CleanMapNames.Contains(request.Value) &&
            !isLoadedAlready)
        {
            _world?.Dispose();

            _client.LoadWorld(request.Value);
            _world = _client.World;

            _logger.LogInformation("Map '{name}' was loaded", request.Value);
            result = Common.Bool.True;
        }

        if (!result.Value)
            _logger.LogError("Map '{name}' does not exist, or CARLA is not connected yet", request.Value);

        return result;
    }

    public override Task<Common.Strings> GetWeatherPresets(
        Empty request,
        ServerCallContext context)
    {
        var result = new Common.Strings();

        if (_isConnected && _client != null)
        {
            var wps = CarlaAPI.WeatherParameters.GetKnownPresets();
            _logger.LogInformation($"Weather presets found: {string.Join(' ', wps.Keys)}");
            result.Items.AddRange(wps.Keys);
        }

        return Task.FromResult(result);
    }

    public override async Task<Common.Bool> SetWeatherPreset(
        Common.String request,
        ServerCallContext context)
    {
        var result = Common.Bool.False;
        var wps = CarlaAPI.WeatherParameters.GetKnownPresets();

        if (_isConnected && _world != null && wps.TryGetValue(request.Value, out var preset))
        {
            _world.Weather = preset;
            _logger.LogInformation("Weather preset '{name}' was loaded", request.Value);
            result = Common.Bool.True;
        }

        if (result != Common.Bool.True)
            _logger.LogError("Weather preset '{name}' does not exist, or CARLA is not connected yet", request.Value);

        return result;
    }

    #region Internal

    const string CARLA_IP = "localhost";
    const int CARLA_PORT = 2000;

    readonly ILogger _logger;
    readonly Tools.Service<Proto.Event>? _baseService;

    bool _isAvailable = false;
    bool _isConnected = false;

    CarlaAPI.Client? _client;
    CarlaAPI.World? _world;
    CarlaAPI.BlueprintLibrary? _library;
    CarlaAPI.Vehicle? _egoCar;

    IReadOnlyList<string> CleanMapNames => _client?.Maps
                .Where(map => !map.EndsWith("_Opt"))
                .Select(map => map.Split('/').Last())
                .ToArray() ?? [];

    #endregion
}
