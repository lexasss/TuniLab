using GrpcClients;

namespace AllLabDevices.Controllers;

internal class CentralConsoleScreen : IController, IDisposable
{
    public static Type[] RequiredGrpcClients => [
        typeof(SoundPlayerClient),
        typeof(SmartEyeClient)
    ];

    public event EventHandler<bool>? ConnectionAttempt;

    public CentralConsoleScreen(
        SoundPlayerClient soundPlayer,
        SmartEyeClient smartEye)
    {
        _soundPlayer = soundPlayer;
        _smartEye = smartEye;

        _smartEye.ConnectionChanged += (s, e) =>
            Console.WriteLine("Smart Eye " + (e 
                ? "connected"
                : "disconnected"));
        _smartEye.IntersectionChanged += (s, e) =>
        {
            if (e.Name == SE_PLANE_NAME)
            {
                _accumulatedTime += 10;
                if (_accumulatedTime >= LONG_GAZE_THRESHOLD)
                {
                    _accumulatedTime = 0;
                    _ = _soundPlayer.PlayTone(_tone440);
                }
            }
            else
            {
                _accumulatedTime = Math.Max(0, _accumulatedTime - 10);
            }

            /*
            if (e.Name == SE_PLANE_NAME && !_isLookingAt)
            {
                _isLookingAt = true;
                _timer.Start();
            }
            else if (e.Name != SE_PLANE_NAME && _isLookingAt)
            {
                _isLookingAt = false;
                _timer.Stop();
            }*/
        };

        if (_smartEye.IsAvailable)
            _ = Connect();
        else
            _smartEye.AvailabilityChanged += (s, e) =>
                _ = Connect();

        _timer.Elapsed += (s, e) =>
            _ = _soundPlayer.PlayTone(_tone440);
    }

    public void Dispose()
    {
        _timer.Dispose();
        GC.SuppressFinalize(this);
    }

    #region Internal

    const string SE_IP = "192.168.0.101";
    const string SE_PLANE_NAME = "CentralConsole";
    const int LONG_GAZE_THRESHOLD = 2500;

    readonly SoundPlayerClient _soundPlayer;
    readonly SmartEyeClient _smartEye;
    readonly System.Timers.Timer _timer = new(LONG_GAZE_THRESHOLD) { 
        AutoReset = false 
    };

    //bool _isLookingAt = false;
    int _accumulatedTime = 0;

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
        var isConnected = await _smartEye.ConnectAsync(SE_IP);
        ConnectionAttempt?.Invoke(this, isConnected);
        return isConnected;
    }

    #endregion
}
