using AllLabDevices.Controllers;
using GrpcClients;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Console;
using Microsoft.Extensions.Options;

namespace AllLabDevices;

internal class Program
{
    static readonly IDemoCase<IController>[] _demoCases = [
        new DemoCase<BeltsTension>("Belts & Brakes", 
            "belt is tighten on sudden brakes",
            ctrl => {
                if (!ctrl.SelectComPort(_logger))
                    return;

                _logger?.LogInformation("Prepare to calibrate the belts, then press any key...");
                Console.ReadKey(true);

                if (!ctrl.PrepareBelt())
                {
                    _logger?.LogError("Failed to prepare the system");
                    return;
                }
            }
        ),
        new DemoCase<CarHorn>("Car Horn",
            "a horn sound is played when the middle button in the steering wheel top-right zone is pressed"),
        new DemoCase<CarTurnLights>("Car Turn Lights",
            "turn lights and sound are activated when the turn signal levers are pulled"),
        new DemoCase<SpeedWarnSign>("Speed Warnings", 
            "the following sign is shown in the left mirror when speed exceeds [1] 15m/s: warning, [2] 19m/s: critical"),
        new DemoCase<RollingSirene>("Sirene",
            "a sound is played by pressing a StreamDeck button [1] blue: around the room, [2] pink: around the seat"),
        new DemoCase<HandGesturingZone>("Hand Gesturing Zone", 
            "a sound is played when the hand stays in the gesturing zone longer than 1 second"),
        new DemoCase<CentralConsoleScreen>("Long Gaze-Offs",
            "a sound is played when gaze is directed to central console for longer than 2.5 seconds",
            ctrl => {
                ctrl.ConnectionAttempt += (s, e) => {
                    if (!e) {
                        Console.WriteLine("Cannot connect to Smart Eye.");
                    }
                    else {
                        Console.WriteLine("Connected to Smart Eye.");
                    }
                };
            }),
    ];

    static ILogger<Program>? _logger;

    static async Task Main(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);

        builder.Logging.AddFilter("Microsoft.Hosting.Lifetime", LogLevel.None);
        builder.Logging.AddConsoleFormatter<PlainConsoleFormatter, ConsoleFormatterOptions>();
        builder.Logging.AddConsole(options =>
        {
            options.FormatterName = "plain";
        });

        ConfigureServices(builder.Services, builder.Configuration);

        var host = builder.Build();
        await host.StartAsync();

        _logger = host.Services.GetRequiredService<ILogger<Program>>();

        if (!await CheckCoreVersion(host.Services, _logger))
        {
            await host.StopAsync();
            return;
        }

        Console.WriteLine("All-Lab-Devices demo is running");
        Console.WriteLine("\nEnabled effects (type Y to enable all):");

        bool acceptAll = false;
        foreach (var demoCase in _demoCases)
            PromptEffect(demoCase, ref acceptAll);

        if (!_demoCases.Any(dc => dc.IsEnabled))
            return;

        Console.WriteLine();

        Communicator communicator;

        try
        {
            communicator = host.Services.GetRequiredService<Communicator>();

            Type[] requiredClients = _demoCases
                .SelectMany(dc => dc.IsEnabled ? dc.RequiredGrpcClients : [])
                .Distinct()
                .ToArray();
            if (!communicator.CheckClientAvailablility(requiredClients))
                throw new InvalidOperationException("One or more required clients are not available.");
            if (!await CheckAssets(host.Services, 
                    _demoCases.Where(dc => dc.IsEnabled),
                    _logger))
                throw new InvalidOperationException("One or more required assets are not located in the Server's folder.\n" + 
                    "Please copy the missing files to the Server's media/sounds folder from the Assets folder.");

            if (requiredClients.Any(rc => rc == typeof(CarlaTelClient)))
                Console.WriteLine("Run CARLA and start driving.\n");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to proceed:");
            return;
        }

        foreach (var demoCase in _demoCases)
            if (demoCase.IsEnabled)
                demoCase.Run(host);

        communicator.Start();

        Console.WriteLine("Press any key to stop...");
        Console.ReadKey(true);

        communicator.Stop();

        foreach (var dc in _demoCases)
            if (dc is IDisposable disposable)
                disposable.Dispose();

        foreach (var client in communicator.Clients)
            if (client is IDisposable disposable)
                disposable.Dispose();
    }

    private static void ConfigureServices(
        IServiceCollection services,
        ConfigurationManager config)
    {
        config.AddJsonFile(
            "settings.json",
            optional: false,
            reloadOnChange: false);

        services.Configure<GrpcSettings>(config);

        services.AddSingleton<ServerClient>();

        services.AddSingleton<TensionRClient>();
        services.AddSingleton<CarlaTelClient>(sp => {
            var carlaClient = new CarlaTelClient(
                sp.GetRequiredService<IOptions<GrpcSettings>>()
            );
            carlaClient.AvailabilityChanged += (s, e) =>
            {
                if (e)
                    carlaClient.SetStreamingFields(["speed", "gforce_longitudinal"]);
            };
            return carlaClient;
        });
        services.AddSingleton<ScreenClient>();
        services.AddSingleton<DrivingClient>();
        services.AddSingleton<SoundPlayerClient>();
        services.AddSingleton<StreamDeckClient>();
        services.AddSingleton<LeapMotionClient>();
        services.AddSingleton<SmartEyeClient>();

        services.AddSingleton<IClient>(sp => sp.GetRequiredService<TensionRClient>());
        services.AddSingleton<IClient>(sp => sp.GetRequiredService<CarlaTelClient>());
        services.AddSingleton<IClient>(sp => sp.GetRequiredService<ScreenClient>());
        services.AddSingleton<IClient>(sp => sp.GetRequiredService<DrivingClient>());
        services.AddSingleton<IClient>(sp => sp.GetRequiredService<SoundPlayerClient>());
        services.AddSingleton<IClient>(sp => sp.GetRequiredService<StreamDeckClient>());
        services.AddSingleton<IClient>(sp => sp.GetRequiredService<LeapMotionClient>());
        services.AddSingleton<IClient>(sp => sp.GetRequiredService<SmartEyeClient>());

        services.AddSingleton<Communicator>();

        services.AddSingleton<BeltsTension>();
        services.AddSingleton<SpeedWarnSign>();
        services.AddSingleton<CarTurnLights>();
        services.AddSingleton<CarHorn>();
        services.AddSingleton<RollingSirene>();
        services.AddSingleton<HandGesturingZone>();
        services.AddSingleton<CentralConsoleScreen>();
    }

    private static async Task<bool> CheckCoreVersion(
        IServiceProvider services, 
        ILogger<Program> logger)
    {
        try
        {
            using var server = services.GetRequiredService<ServerClient>();
            if (server.CoreVersion != Common.Constants.CORE_VERSION)
            {
                throw new Exception(
                    "Cannot run the app, as it uses another core version " +
                    $"({Common.Constants.CORE_VERSION}) than the server " +
                    $"({server.CoreVersion})");
            }
            else if (server.CoreBuildTime != Core.BuildInfo.BuildTime)
            {
                Console.Write(
                        $"Core build time {Core.BuildInfo.BuildTime} differs " +
                        $"from the one used by the server ({server.CoreBuildTime}), " +
                        "threfore the functionality may differ " +
                        "causing either the server or the app to crash\n\n" +
                        "Do you want to continue [y/N]? ");
                var input = Console.ReadLine();
                if (input?.Trim().ToLower() != "y")
                {
                    return false;
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogCritical(ex.Message);
            Console.WriteLine("Terminating the app...");

            return false;
        }

        return true;
    }

    private static async Task<bool> CheckAssets(
        IServiceProvider services,
        IEnumerable<IDemoCase<IController>> demoCases,
        ILogger<Program> logger)
    {
        try
        {
            var screen = services.GetRequiredService<ScreenClient>();
            var soundPlayer = services.GetRequiredService<SoundPlayerClient>();

            var existingMediaFiles = await screen.GetFiles();
            var existingSoundFiles = await soundPlayer.GetFiles();

            var missingMediaFiles = demoCases.SelectMany(dc => dc.RequiredMediaFiles)
                .Distinct()
                .Where(f => !existingMediaFiles.Contains(f))
                .ToList();
            missingMediaFiles.ForEach(f => logger.LogError("Missing media file: {file}", f));

            var missingSoundFiles = demoCases.SelectMany(dc => dc.RequiredSoundFiles)
                .Distinct()
                .Where(f => !existingSoundFiles.Contains(f))
                .ToList();
            missingSoundFiles.ForEach(f => logger.LogError("Missing sound file: {file}", f));

            if (missingMediaFiles.Count != 0 || missingSoundFiles.Count != 0)
            {
                return false;
            }
        }
        catch
        {
            return false;
        }

        return true;
    }

    private static void PromptEffect(IDemoCase<IController> demoCase, ref bool acceptAll)
    {
        var c = '\0';

        Console.WriteLine($" - {demoCase.Name}");
        Console.Write($"     {demoCase.Prompt}" + (acceptAll ? "[Y] " : " [Y/n] "));
        if (!acceptAll)
        {
            c = Console.ReadKey(true).KeyChar;
            acceptAll = c == 'Y';
        }

        demoCase.IsEnabled = c == 'y' || c == '\n' || c == '\r' || acceptAll;
        Console.WriteLine(demoCase.IsEnabled ? "+" : "-");
    }
}
