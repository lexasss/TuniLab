using GrpcClients;

namespace AllLabDevices.Controllers;

internal class CarHorn : IController
{
    public static Type[] RequiredGrpcClients => [
        typeof(SoundPlayerClient),
        typeof(DrivingClient)
    ];

    public static string[] RequiredSoundFiles => [
        SOUND_FILENAME
    ];

    public CarHorn(
        SoundPlayerClient soundPlayer,
        DrivingClient driving)
    {
        _soundPlayer = soundPlayer;
        _soundPlayer.PlaybackFinished += (s, e) =>
        {
            if (e.Equals(SOUND_FILENAME, StringComparison.CurrentCultureIgnoreCase))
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
                        Filename = SOUND_FILENAME
                    });
                    _isPlayingHornSound = true;
                }

                _isHornButtonPressed = e.TopRightButton2.IsPressed;
            }
        };
    }

    #region Internal

    const string SOUND_FILENAME = "car-horn.mp3";

    readonly SoundPlayerClient _soundPlayer;
    readonly DrivingClient _driving;

    bool _isHornButtonPressed = false;
    bool _isPlayingHornSound = false;

    #endregion
}
