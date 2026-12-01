using GrpcClients;

namespace BeltsBrakes.Controllers;

internal class CarHorn : IController
{
    public static Type[] RequiredGrpcClients => [
        typeof(SoundPlayerClient),
        typeof(DrivingClient)
    ];

    public CarHorn(
        SoundPlayerClient soundPlayer,
        DrivingClient driving)
    {
        _soundPlayer = soundPlayer;
        _soundPlayer.PlaybackFinished += (s, e) =>
        {
            if (e.StartsWith("car-horn"))
            {
                _isPlayingHornSound = false;
            }
        };

        _driving = driving;
        _driving.DataUpdated += (s, e) =>
        {
            if (_driving.IsStreamingData && _soundPlayer.IsAvailable && !_isPlayingHornSound)
            {
                if (e.TopRightButton2.IsPressed && !_isHornButtonPressed)
                {
                    _soundPlayer.DeviceId = string.Empty; // default device
                    _ = _soundPlayer.PlayFile(new SoundPlayer.FileDescription
                    {
                        Filename = "car-horn.mp3"
                    });
                    _isPlayingHornSound = true;
                }

                _isHornButtonPressed = e.TopRightButton2.IsPressed;
            }
        };
    }

    public void Dispose()
    {
        _soundPlayer.Dispose();
        _driving.Dispose();

        GC.SuppressFinalize(this);
    }

    #region Internal

    readonly SoundPlayerClient _soundPlayer;
    readonly DrivingClient _driving;

    bool _isHornButtonPressed = false;
    bool _isPlayingHornSound = false;

    #endregion
}
