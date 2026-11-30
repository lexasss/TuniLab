using GrpcClients;

namespace BeltsBrakes;

internal class CentralConsoleScreenController : IController
{
    public static Type[] RequiredGrpcClients => [
        typeof(SoundPlayerClient),
        typeof(SmartEyeClient)
    ];

    public event EventHandler<bool>? ConnectionAttempt;

    public CentralConsoleScreenController(
        SoundPlayerClient soundPlayerClient,
        SmartEyeClient smartEyeClient)
    {
        _soundPlayerClient = soundPlayerClient;
        _smartEyeClient = smartEyeClient;

        _smartEyeClient.ConnectionChanged += (s, e) =>
            Console.WriteLine("Smart Eye " + (e 
                ? "connected"
                : "disconnected"));
        _smartEyeClient.IntersectionChanged += (s, e) =>
        {
            if (e.Name == SE_PLANE_NAME && !_isLookingAt)
            {
                _isLookingAt = true;
                _timer.Start();
            }
            else if (e.Name != SE_PLANE_NAME && _isLookingAt)
            {
                _isLookingAt = false;
                _timer.Stop();
            }
        };

        if (_smartEyeClient.IsAvailable)
            _ = Connect();
        else
            _smartEyeClient.AvailabilityChanged += (s, e) =>
                _ = Connect();

        _timer.Elapsed += (s, e) =>
            _ = _soundPlayerClient.PlayTone(_tone440);
    }

    public void Dispose()
    {
        _timer.Dispose();
        _soundPlayerClient.Dispose();
        _smartEyeClient.Dispose();
        GC.SuppressFinalize(this);
    }

    #region Internal

    const string SE_IP = "192.168.0.101";
    const string SE_PLANE_NAME = "CentralConsole";
    const int LONG_GAZE_THRESHOLD = 2500;

    readonly SoundPlayerClient _soundPlayerClient;
    readonly SmartEyeClient _smartEyeClient;
    readonly System.Timers.Timer _timer = new(LONG_GAZE_THRESHOLD) { 
        AutoReset = false 
    };

    bool _isLookingAt = false;

    readonly SoundPlayer.ToneDescription _tone440 = new()
    {
        ToneType = SoundPlayer.ToneType.Triangle,
        Frequency = 440,
        Gain = 1,
        PulseDuration = 0,
        TotalDuration = 300
    };

    private async Task<bool> Connect()
    {
        Console.WriteLine("Connecting to Smart Eye...");
        var isConnected = await _smartEyeClient.ConfigureAndConnectAsync(SE_IP);
        ConnectionAttempt?.Invoke(this, isConnected);
        return isConnected;
    }

    #endregion
}
