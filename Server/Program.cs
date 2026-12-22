using Grpc.Core;
using Grpc.Reflection;
using Grpc.Reflection.V1Alpha;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using System.Diagnostics.CodeAnalysis;
using ServiceDescriptor = Google.Protobuf.Reflection.ServiceDescriptor;

[assembly: SuppressMessage("Performance", "CA1873:Avoid potentially expensive logging")]
[assembly: SuppressMessage("Performance", "CA2254:Logging format should not vary")]

namespace Server;

class Program
{
    record GrpcService(IService Service, Grpc.Core.Server Server);

    static Microsoft.Extensions.Logging.ILogger? _logger;

    public async static Task Main()
    {
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.Console(
                outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {SourceContext} - {Message:lj}{NewLine}",
                theme: Tools.ConsoleTheme.Theme)
            .WriteTo.File(  
                "logs/app.log",
                rollingInterval: RollingInterval.Day,
                outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss} {Level:u3}] {SourceContext} {Message:lj}{NewLine}{Exception}")
            .CreateLogger();

        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("settings.json", optional: true, reloadOnChange: false)
            .Build();

        var serviceCollection = new ServiceCollection();

        serviceCollection.AddAppSettings(configuration);
        serviceCollection.AddLogging(builder =>
        {
            builder.ClearProviders();
            builder.AddSerilog();
        });

        serviceCollection.AddTransient<ServerService>();
        serviceCollection.AddTransient<LeapMotion.LeapMotionService>();
        serviceCollection.AddTransient<MyGaze.MyGazeService>();
        serviceCollection.AddTransient<TobiiEyeX.TobiiEyeXService>();
        serviceCollection.AddTransient<SmartEye.SmartEyeService>();
        serviceCollection.AddTransient<SoundPlayer.SoundPlayerService>();
        serviceCollection.AddTransient<Screen.ScreenService>();
        serviceCollection.AddTransient<Pointing.PointingService>();
        serviceCollection.AddTransient<TensionR.TensionRService>();
        serviceCollection.AddTransient<StreamDeck.StreamDeckService>();
        serviceCollection.AddTransient<Driving.DrivingService>();
        serviceCollection.AddTransient<Camera.CameraService>();
        serviceCollection.AddTransient<Carla.CarlaService>();
        serviceCollection.AddTransient<CarlaLib.CarlaLibService>();

        var serviceProvider = serviceCollection.BuildServiceProvider();

        var loggerFactory = serviceProvider.GetRequiredService<ILoggerFactory>();
        _logger = loggerFactory.CreateLogger("MAIN");
        _logger.LogInformation("Core version {version}, build time {bt}", Common.Constants.CORE_VERSION, Core.BuildInfo.BuildTime);

        var creators = new Task<GrpcService?>[]
        {/*
            CreateService<ServerService>(
                serviceProvider,
                "Server",
                (int)Common.Ports.Server,
                GrpcServer.Dispatcher.Descriptor,
                service => GrpcServer.Dispatcher.BindService(
                    (GrpcServer.Dispatcher.DispatcherBase)service
                )
            ),
            CreateService<LeapMotion.LeapMotionService>(
                serviceProvider,
                "LeapMotion",
                (int)Common.Ports.LeapMotion,
                global::LeapMotion.Dispatcher.Descriptor,
                service => global::LeapMotion.Dispatcher.BindService(
                    (global::LeapMotion.Dispatcher.DispatcherBase)service
                )
            ),
            CreateService<MyGaze.MyGazeService>(
                serviceProvider,
                "MyGaze",
                (int)Common.Ports.MyGaze,
                Gaze.Dispatcher.Descriptor,
                service => Gaze.Dispatcher.BindService(
                    (Gaze.Dispatcher.DispatcherBase)service
                )
            ),
            CreateService<TobiiEyeX.TobiiEyeXService>(
                serviceProvider,
                "Tobii EyeX",
                (int)Common.Ports.TobiiEyeX,
                Gaze.Dispatcher.Descriptor,
                service => Gaze.Dispatcher.BindService(
                    (Gaze.Dispatcher.DispatcherBase)service
                )
            ),
            CreateService<SmartEye.SmartEyeService>(
                serviceProvider,
                "Smart Eye",
                (int)Common.Ports.SmartEye,
                global::SmartEye.Dispatcher.Descriptor,
                service => global::SmartEye.Dispatcher.BindService(
                    (global::SmartEye.Dispatcher.DispatcherBase)service
                )
            ),
            CreateService<SoundPlayer.SoundPlayerService>(
                serviceProvider,
                "Sound Player",
                (int)Common.Ports.SoundPlayer,
                global::SoundPlayer.Dispatcher.Descriptor,
                service => global::SoundPlayer.Dispatcher.BindService(
                    (global::SoundPlayer.Dispatcher.DispatcherBase)service
                )
            ),
            CreateService<Screen.ScreenService>(
                serviceProvider,
                "Screen",
                (int)Common.Ports.Screen,
                global::Screen.Dispatcher.Descriptor,
                service => global::Screen.Dispatcher.BindService(
                    (global::Screen.Dispatcher.DispatcherBase)service
                )
            ),
            CreateService<Pointing.PointingService>(
                serviceProvider,
                "Pointing",
                (int)Common.Ports.Pointing,
                global::Pointing.Dispatcher.Descriptor,
                service => global::Pointing.Dispatcher.BindService(
                    (global::Pointing.Dispatcher.DispatcherBase)service
                )
            ),
            CreateService<TensionR.TensionRService>(
                serviceProvider,
                "TensionR Belt",
                (int)Common.Ports.TensionR,
                global::TensionR.Dispatcher.Descriptor,
                service => global::TensionR.Dispatcher.BindService(
                    (global::TensionR.Dispatcher.DispatcherBase)service
                )
            ),
            CreateService<StreamDeck.StreamDeckService>(
                serviceProvider,
                "Stream Deck",
                (int)Common.Ports.StreamDeck,
                global::StreamDeck.Dispatcher.Descriptor,
                service => global::StreamDeck.Dispatcher.BindService(
                    (global::StreamDeck.Dispatcher.DispatcherBase)service
                )
            ),
            CreateService<Driving.DrivingService>(
                serviceProvider,
                "Driving",
                (int)Common.Ports.Driving,
                global::Driving.Dispatcher.Descriptor,
                service => global::Driving.Dispatcher.BindService(
                    (global::Driving.Dispatcher.DispatcherBase)service
                )
            ),
            CreateService<Camera.CameraService>(
                serviceProvider,
                "Camera",
                (int)Common.Ports.Camera,
                global::Camera.Dispatcher.Descriptor,
                service => global::Camera.Dispatcher.BindService(
                    (global::Camera.Dispatcher.DispatcherBase)service
                )
            ),
            CreateService<Carla.CarlaService>(
                serviceProvider,
                "Carla",
                (int)Common.Ports.Carla,
                global::Carla.Dispatcher.Descriptor,
                service => global::Carla.Dispatcher.BindService(
                    (global::Carla.Dispatcher.DispatcherBase)service
                )
            ),*/
            CreateService<CarlaLib.CarlaLibService>(
                serviceProvider,
                "CarlaLib",
                (int)Common.Ports.CarlaLib,
                global::CarlaLib.Dispatcher.Descriptor,
                service => global::CarlaLib.Dispatcher.BindService(
                    (global::CarlaLib.Dispatcher.DispatcherBase)service
                )
            ),
        };

        Task.WaitAll(creators);
        _ = Task.Run(async () =>
        {
            await Task.Delay(500);
            /*
            if (!Python.Runtime.PythonEngine.IsInitialized)
            {
                Python.Runtime.Runtime.PythonDLL = @"C:\Python-3.7.9-win32\python37.dll";
                try
                {
                    Python.Runtime.PythonEngine.Initialize();
                    Python.Runtime.PythonEngine.BeginAllowThreads();
                }
                catch
                {
                    Console.WriteLine("Failed to load Python");
                    return;
                }
            }*/

            var carlalib = serviceProvider.GetRequiredService<CarlaLib.CarlaLibService>();
            await carlalib.Configure(new global::CarlaLib.Config(), null);
            var maps = await carlalib.GetMaps(new Google.Protobuf.WellKnownTypes.Empty(), null);
            foreach (var map in maps.Items)
                Console.WriteLine(map);
        });

        List<IService> services = [];
        List<Grpc.Core.Server> servers = [];
        foreach (var creator in creators)
        {
            if (creator.Result != null)
            {
                services.Add(creator.Result.Service);
                servers.Add(creator.Result.Server);
            }
        }
        /*
        var telemetryServices = services
            .Where(s => s is ITelemetryService)
            .Cast<ITelemetryService>();

        var xmodalSettings = serviceProvider.GetRequiredService<XModalSettings>();
        XModalApi.XModalWsClient xmodalClient = xmodalSettings.ClientMode switch { 
            XModalClientMode.Dynamic => InitializeXModalDynamicClient(telemetryServices),
            XModalClientMode.Static => InitializeXModalStaticClient(telemetryServices),
            _ => throw new Exception($"Unknown X-Modal client mode: {xmodalSettings.ClientMode}")
        };  

        await xmodalClient.ConnectAsync();
        */
        Console.WriteLine("Press any key to stop the server...");
        Console.ReadKey(true);

        //await xmodalClient.DisconnectAsync();

        foreach (var service in services)
            service.Dispose();

        Task.WaitAll(servers.Select(server =>
            server.ShutdownAsync()
        ));
    }

    private static async Task<GrpcService?> CreateService<T>(
        IServiceProvider serviceProvider,
        string name,
        int port,
        ServiceDescriptor descriptor,
        Func<IService, ServerServiceDefinition> getBoundService) 
            where T : IService
    {
        IService service = await Task.Run(() => 
            serviceProvider.GetRequiredService<T>()
        );

        if (service.IsAvailable())
        {
            var reflectionServiceImpl = new ReflectionServiceImpl(
                descriptor,
                ServerReflection.Descriptor
            );
            var server = new Grpc.Core.Server
            {
                Services = {
                    getBoundService(service),
                    ServerReflection.BindService(reflectionServiceImpl)
                },
                Ports = {
                    new ServerPort(
                        "0.0.0.0",
                        port,
                        ServerCredentials.Insecure
                    )
                }
            };
            server.Start();

            _logger?.LogInformation("{name} server is listening on port {port}",
                name, port);

            return new GrpcService(service, server);
        }
        else
        {
            service.Dispose();
        }

        return null;
    }

    private static XModalApi.StaticClient InitializeXModalStaticClient(
        IEnumerable<ITelemetryService> telemetryServices)
    {
        var xsc = new XModalApi.StaticClient("TuniLab", "tunilab", "1.0");

        xsc.Ready += (s, e) =>
        {
            _logger?.LogInformation("{xmclient} X-Modal client got ID = {deviceId}.", xsc.Label, xsc.DeviceId);

            foreach (var ts in telemetryServices)
            {
                foreach (var source in ts.XModalSources)
                {
                    _logger?.LogInformation("{xmclient} X-Modal input node created: {deviceType}/{type}/{channel}",
                        xsc.Label, xsc.DeviceType, source.Type, source.Channel);
                    xsc.AttachSource(source);
                }
            }
        };

        xsc.Error += (s, e) =>
        {
            _logger?.LogError("{xmclient} X-Modal client error: {error}", xsc.Label, e);
        };

        xsc.Disconnected += (s, e) =>
        {
            _logger?.LogInformation("{xmclient} X-Modal client disconnected" +
                (e == XModalApi.DisconnectionReason.StoppedFromServer ? " by server": ""),
                xsc.Label);
        };

        return xsc;
    }

    private static XModalApi.LiveInput InitializeXModalDynamicClient(
        IEnumerable<ITelemetryService> telemetryServices)
    {
        var xdc = new XModalApi.LiveInput("TuniLabLive", "tunilablive", "1.0");

        foreach (var ts in telemetryServices)
        {
            foreach (var source in ts.XModalSources)
            {
                _logger?.LogInformation("{xmclient} X-Modal input node created: {deviceType}/{type}/{channel}",
                    xdc.Label, xdc.DeviceType, source.Type, source.Channel);
                var liveParameter = new XModalApi.LiveParameter(
                    $"{source.Type}_{source.Channel}",
                    $"{source.Type} {source.Channel}",
                    source.Min, source.Max);
                source.ValueChanged += (s, e) =>
                {
                    liveParameter.Set(e[0]);
                };
                xdc.AddChannel(liveParameter);
            }
        }

        xdc.Ready += (s, e) =>
        {
            _logger?.LogInformation("{xmclient} X-Modal client got ID = {deviceId}.", xdc.Label, xdc.DeviceId);
            _logger?.LogInformation("{xmclient} X-Modal client OSC prefix = {prefix}", xdc.Label, xdc.OscPrefix);
        };

        xdc.Error += (s, e) =>
        {
            _logger?.LogError("{xmclient} X-Modal client error: {error}", xdc.Label, e);
        };

        xdc.Disconnected += (s, e) =>
        {
            _logger?.LogInformation("{xmclient} X-Modal client disconnected" +
                (e == XModalApi.DisconnectionReason.StoppedFromServer ? " by server" : ""),
                xdc.Label);
        };

        return xdc;
    }
}
