using GrpcClients;

namespace BeltsBrakes;

internal class HandGesturingZoneController : IController
{
    public static Type[] RequiredGrpcClients => [
        typeof(SoundPlayerClient),
        typeof(LeapMotionClient)
    ];

    public HandGesturingZoneController(
        SoundPlayerClient soundPlayerClient,
        LeapMotionClient leapMotionClient)
    {
        _soundPlayerClient = soundPlayerClient;
        _leapMotionClient = leapMotionClient;

        if (_leapMotionClient.IsAvailable)
            SetGesturingZone();
        else
            _leapMotionClient.AvailabilityChanged += (s, e) =>
                SetGesturingZone();

        _leapMotionClient.HandProximityChanged += (s, e) =>
        {
            if (e && !_timer.Enabled)
            {
                _timer.Start();
            }
            else if (!e)
            {
                if (_timer.Enabled)
                    _timer.Stop();
                else
                    _ = _soundPlayerClient.PlayFile(_fileOut);
            }
        };

        _timer.Elapsed += (s, e) =>
            _ = _soundPlayerClient.PlayFile(_fileIn);
    }

    public void Dispose()
    {
        _timer.Dispose();
        _soundPlayerClient.Dispose();
        _leapMotionClient.Dispose();
        GC.SuppressFinalize(this);
    }

    #region Internal

    readonly static Common.Vector ZONE_CORNER_1 = new()
    {
        X = -80,
        Y = 50,
        Z = -80
    };
    readonly static Common.Vector ZONE_CORNER_2 = new()
    {
        X = 80,
        Y = 400,
        Z = 80
    };


    readonly SoundPlayerClient _soundPlayerClient;
    readonly LeapMotionClient _leapMotionClient;
    readonly System.Timers.Timer _timer = new(1000) { 
        AutoReset = false 
    };

    readonly SoundPlayer.FileDescription _fileIn = new()
    {
        Filename = "in.mp3"
    };

    readonly SoundPlayer.FileDescription _fileOut = new()
    {
        Filename = "out.mp3"
    };

    private void SetGesturingZone()
    {
        _leapMotionClient.Configure(
            ZONE_CORNER_1,
            ZONE_CORNER_2);
    }

    #endregion
}
