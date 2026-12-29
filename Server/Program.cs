using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using Spectre.Console;
using Spectre.Console.Cli;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;

[assembly: SuppressMessage("Performance", "CA1873:Avoid potentially expensive logging")]
[assembly: SuppressMessage("Performance", "CA2254:Logging format should not vary")]

namespace Server;

class Program : Command<CliSettings>
{
    static Microsoft.Extensions.Logging.ILogger? _logger;

    public static int Main(string[] args)
    {
        if (args.Any(arg => arg == "--help" || arg == "-h"))
        {
            return new CommandApp<Program>().Run(args);
        }

        TypeDescriptor.AddAttributes(
            typeof(ServiceTypes),
            new TypeConverterAttribute(typeof(ServiceTypesConverter)));

        var app = new CommandApp<Program>();
        app.Configure(config =>
        {
            config.SetApplicationCulture(CultureInfo.GetCultureInfo("en-US"));
            config.SetApplicationName($"{Assembly.GetExecutingAssembly().FullName?.Split(',')[0]}.exe");
        });

        return app.Run(args);
    }

    /// <summary>
    /// Called internally by <see cref="Command"/> base class
    /// </summary>
    /// <param name="context">Base class context</param>
    /// <param name="settings">Parsed command line settings</param>
    /// <param name="cts">Cancellation token</param>
    /// <returns>0 as marker than user did not requested to exit, non-zero otherwise</returns>
    public override int Execute(CommandContext context, CliSettings settings, CancellationToken cts)
    {
        if (!settings.Resolve())
        {
            AnsiConsole.WriteLine("Exiting...");
            return -1;
        }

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
        serviceCollection.AddTransient<CarlaTel.CarlaTelService>();
        serviceCollection.AddTransient<CarlaLib.CarlaLibService>();

        var serviceProvider = serviceCollection.BuildServiceProvider();

        var loggerFactory = serviceProvider.GetRequiredService<ILoggerFactory>();
        _logger = loggerFactory.CreateLogger("MAIN");
        _logger.LogInformation("Core version {version}, build time {bt}",
            Common.Constants.CORE_VERSION,
            Core.BuildInfo.BuildTime);

        var serviceFactories = ServiceFactory.CreateFactories(
            serviceProvider,
            settings.Services);

        Task.WaitAll(serviceFactories);

        List<IService> services = [];
        List<Grpc.Core.Server> servers = [];
        foreach (var factory in serviceFactories)
        {
            var grpcService = factory.Result;
            if (grpcService != null)
            {
                services.Add(grpcService.Service);
                servers.Add(grpcService.Server);

                if (grpcService.Name != null)
                    _logger?.LogInformation("{name} server is listening on port {port}",
                        grpcService.Name, grpcService.Port);
            }
        }

        XModalApi.XModalWsClient? xmodalClient = XModalClientFactory.Create(
            serviceProvider,
            services);
        xmodalClient?.ConnectAsync().Wait(CancellationToken.None);

        Console.WriteLine("Press any key to stop the server...");
        Console.ReadKey(true);

        xmodalClient?.DisconnectAsync().Wait(CancellationToken.None);

        foreach (var service in services)
            service.Dispose();

        Task.WaitAll(servers.Select(server =>
            server.ShutdownAsync()
        ), CancellationToken.None);

        return 0;
    }
}
