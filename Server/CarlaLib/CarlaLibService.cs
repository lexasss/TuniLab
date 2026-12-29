using global::Carla.Extensions;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Microsoft.Extensions.Logging;
using static SmartEyeTools.Data;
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
        DestroySpawnedObjects();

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
                _egoCar = _world.EgoCar?.AsVehicle;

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
            _egoCar?.Dispose();
            _library?.Dispose();
            _world?.Dispose();

            _client.LoadWorld(request.Value);
            _world = _client.World;
            _library = _world.BlueprintLibrary;
            _egoCar = _world.EgoCar?.AsVehicle;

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

    public override async Task<Common.Strings> GetBlueprintNames(
        Proto.ActorRequest request,
        ServerCallContext context)
    {
        var result = new Common.Strings();

        if (_isConnected && _world != null)
        {
            var bpLib = _world.BlueprintLibrary;
            var bps = request.Type switch
            {
                Proto.ActorType.StaticObjects => bpLib.StaticObjects,
                Proto.ActorType.Walkers => bpLib.Walkers,
                Proto.ActorType.Vehicles => bpLib.Vehicles,
                Proto.ActorType.Cars => bpLib.Cars,
                Proto.ActorType.BikesAndBycicles => bpLib.NotCars,
                _ => bpLib
            };

            result.Items.AddRange(bps.Select(bp => bp.Id)); 
        }

        return result;
    }

    public override async Task<Proto.IntArray> SpawnAtEgoCar(
        Proto.SpawningVehiclesAtEgoCar request,
        ServerCallContext context)
    {
        var result = new Proto.IntArray();

        if (!_isConnected || _client == null || _world == null || _egoCar == null)
            return result;

        var egoTransform = _egoCar.Transform;
        var bpLib = _world.BlueprintLibrary;

        var egoCarWaypoint = _world.Map.GetWaypoint(egoTransform.Location);
        if (egoCarWaypoint != null)
        {
            var cmds = new List<CarlaAPI.Commands.SpawnActor>();
            foreach (var so in request.Items)
            {
                var waypoints = so.Distance > 0
                    ? egoCarWaypoint.Next(so.Distance)
                    : egoCarWaypoint.Previous(Math.Abs(so.Distance));

                var waypoint = waypoints.FirstOrDefault();

                if (so.Lane == Proto.Lane.Right)
                    waypoint = waypoint?.RightLane;
                else if (so.Lane == Proto.Lane.Left)
                    waypoint = waypoint?.LeftLane;

                if (waypoint == null)
                    continue;

                _logger.LogInformation("Spawning waypoint on lane '{id}'", waypoint.LaneId);

                var blueprint = bpLib.Filter(so.BlueprintName).FirstOrDefault();
                if (blueprint == null)
                    continue;

                var cmdSpawn = new CarlaAPI.Commands.SpawnActor(blueprint, waypoint.Transform);
                cmds.Add(cmdSpawn);
            }

            if (cmds.Count > 0)
            { 
                var responses = _client.ApplyBatchSync(cmds);
                var actorIds = HandleBatchResponses("Spawning objects", responses);
                var spawnedActorIds = actorIds.Where(id => id > 0);
                _spawnedObjectIds.AddRange(spawnedActorIds);

                result.Items.AddRange(actorIds);

                if (request.EnableAutopilot && spawnedActorIds.Any())
                {
                    List<CarlaAPI.Commands.CommandBase> autopilotCommands = [];
                    foreach (int id in spawnedActorIds)
                        autopilotCommands.Add(new CarlaAPI.Commands.SetAutopilot(id, true));

                    responses = _client.ApplyBatchSync(autopilotCommands);
                    HandleBatchResponses("Enabling autopilot", responses);
                }
            }
        }

        return result;
    }

    public override async Task<Empty> DestroySpawnedObjects(
        Proto.IntArray request,
        ServerCallContext context)
    {
        if (!_isConnected || _client == null || _world == null)
            return new Empty();

        var ids = new List<int>();
        if (request.Items.Count > 0)
            ids.AddRange(request.Items);
        else
            ids.AddRange(_spawnedObjectIds);

        var commands = ids
            .Select(id => new CarlaAPI.Commands.DestroyActor(id))
            .ToList();

        if (commands.Count > 0)
        {
            var responses = _client.ApplyBatchSync(commands);
            HandleBatchResponses("Destroying spawned objects", responses);

            foreach (var id in ids)
                _spawnedObjectIds.Remove(id);
        }

        return new Empty();
    }

    #region Internal

    record class SpawningActorInfo(string Name, int Id);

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
    readonly List<int> _spawnedObjectIds = [];

    IReadOnlyList<string> CleanMapNames => _client?.Maps
                .Where(map => !map.EndsWith("_Opt"))
                .Select(map => map.Split('/').Last())
                .ToArray() ?? [];

    private List<int> HandleBatchResponses(
        string commandInfo,
        IEnumerable<CarlaAPI.Commands.Response> responses)
    {
        List<int> actorIds = [];
        _logger.LogInformation(commandInfo);
        foreach (var response in responses)
        {
            var isError = !string.IsNullOrEmpty(response.Error);
            actorIds.Add(isError ? 0 : response.ActorId);

            if (isError)
                _logger.LogError("  failed: {error}", response.Error);
            else
                _logger.LogInformation("  [{id}] OK", response.ActorId);
        }
        return actorIds;
    }

    private void DestroySpawnedObjects()
    {
        if (_world == null || _client == null || _spawnedObjectIds.Count == 0)
            return;

        var commands = _spawnedObjectIds
            .Select(id => _world.GetActor(id))
            .Where(actor => actor is not null)
            .Select(actor => new CarlaAPI.Commands.DestroyActor(actor!))
            .ToList();

        if (commands.Count > 0)
        {
            var responses = _client.ApplyBatchSync(commands);
            HandleBatchResponses("Destroying spawned objects", responses);
        }
    }

    #endregion
}
