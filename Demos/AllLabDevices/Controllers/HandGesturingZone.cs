using GrpcClients;

namespace AllLabDevices.Controllers;

internal class HandGesturingZone : IController, IDisposable
{
    public static Type[] RequiredGrpcClients => [
        typeof(SoundPlayerClient),
        typeof(LeapMotionClient)
    ];

    public static string[] RequiredSoundFiles => [
        SOUND_IN_FILENAME,
        SOUND_OUT_FILENAME
    ];

    public HandGesturingZone(
        SoundPlayerClient soundPlayer,
        LeapMotionClient leapMotion)
    {
        _soundPlayer = soundPlayer;
        _leapMotion = leapMotion;

        if (_leapMotion.IsAvailable)
            SetGesturingZone();
        else
            _leapMotion.AvailabilityChanged += (s, e) =>
                SetGesturingZone();

        _leapMotion.HandProximityChanged += (s, e) =>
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
                    _ = _soundPlayer.PlayFile(_fileOut);
            }
        };

        _timer.Elapsed += (s, e) =>
            _ = _soundPlayer.PlayFile(_fileIn);
    }

    public void Dispose()
    {
        _timer.Dispose();
        GC.SuppressFinalize(this);
    }

    #region Internal

    const string SOUND_IN_FILENAME = "in.mp3";
    const string SOUND_OUT_FILENAME = "out.mp3";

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


    readonly SoundPlayerClient _soundPlayer;
    readonly LeapMotionClient _leapMotion;
    readonly System.Timers.Timer _timer = new(1000) { 
        AutoReset = false 
    };

    readonly SoundPlayer.FileDescription _fileIn = new()
    {
        Filename = SOUND_IN_FILENAME
    };

    readonly SoundPlayer.FileDescription _fileOut = new()
    {
        Filename = SOUND_OUT_FILENAME
    };

    private void SetGesturingZone()
    {
        _leapMotion.Configure(
            ZONE_CORNER_1,
            ZONE_CORNER_2);
    }

    #endregion
}
