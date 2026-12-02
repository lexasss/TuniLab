using GrpcClients;

namespace AllLabDevices.Controllers;

internal class CarTurnLights : IController
{
    public static Type[] RequiredGrpcClients => [
        typeof(SoundPlayerClient),
        typeof(ScreenClient),
        typeof(DrivingClient)
    ];

    public static string[] RequiredMediaFiles => [
        TURN_SIGN_LEFT_FILENAME,
        TURN_SIGN_RIGHT_FILENAME
    ];

    public static string[] RequiredSoundFiles => [
        SOUND_FILENAME
    ];

    public CarTurnLights(
        SoundPlayerClient soundPlayer,
        ScreenClient screen,
        DrivingClient driving)
    {
        _soundPlayer = soundPlayer;
        _screen = screen;
        _driving = driving;

        _driving.DataUpdated += (s, e) =>
        {
            if (_driving.IsStreamingData &&
                _soundPlayer.IsAvailable &&
                !_isPlayingTurnSignalSound)
            {
                if (e.LeftPaddleShifter.IsPressed && !_isLeftPaddlePressed)
                {
                    _ = ShowTurnLight(Direction.Left);
                    PlayTurnSignal();
                }
                else if (e.RightPaddleShifter.IsPressed && !_isRightPaddlePressed)
                {
                    _ = ShowTurnLight(Direction.Right);
                    PlayTurnSignal();
                }

                _isLeftPaddlePressed = e.LeftPaddleShifter.IsPressed;
                _isRightPaddlePressed = e.RightPaddleShifter.IsPressed;
            }
        };

        _soundPlayer.PlaybackFinished += (s, e) =>
        {
            if (e.Equals(SOUND_FILENAME, StringComparison.CurrentCultureIgnoreCase))
            {
                _isPlayingTurnSignalSound = false;
            }
        };

        _screens = _screen.GetScreens().Items.ToArray();

        _screen.MediaHidden += (s, e) =>
        {
            _mediaId = null;
        };
    }

    #region Internal

    enum Direction { Left, Right }
    record TurnSign(string ScreenName, string ImageFilename, float XPosition);

    const int TURN_DURATION = 2000; // ms
    const string SOUND_FILENAME = "car-turn-signal.mp3";
    const string TURN_SIGN_LEFT_FILENAME = "car-turn-left-sign.png";
    const string TURN_SIGN_RIGHT_FILENAME = "car-turn-right-sign.png";

    readonly Dictionary<Direction, TurnSign> _turnSigns = new() {
        { Direction.Left, new TurnSign("Dashboard", TURN_SIGN_LEFT_FILENAME, 150) },
        { Direction.Right, new TurnSign("Dashboard", TURN_SIGN_RIGHT_FILENAME, 1670) },
    };

    readonly SoundPlayerClient _soundPlayer;
    readonly ScreenClient _screen;
    readonly DrivingClient _driving;
    readonly Screen.Screen[] _screens;

    string? _mediaId;

    bool _isLeftPaddlePressed = false;
    bool _isRightPaddlePressed = false;
    bool _isPlayingTurnSignalSound = false;

    private void PlayTurnSignal()
    {
        if (_isPlayingTurnSignalSound)
            _soundPlayer.Clear();

        _soundPlayer.DeviceId = string.Empty; // default device
        _ = _soundPlayer.PlayFile(new SoundPlayer.FileDescription
        {
            Filename = SOUND_FILENAME
        });
        _isPlayingTurnSignalSound = true;
    }

    private async Task ShowTurnLight(Direction direction)
    {
        if (_mediaId != null)
        {
            _screen.Hide(_mediaId);
            _mediaId = null;
        }

        while (_mediaId != null)
        {
            await Task.Delay(20);
        }

        var turnSign = _turnSigns[direction];
        var screen = _screens.FirstOrDefault(item => item.Name == turnSign.ScreenName) ?? _screens.FirstOrDefault();

        if (screen == null)
            return;

        _mediaId = await _screen.Show(
            turnSign.ImageFilename,
            screen.Id,
            new Common.Point() { X = turnSign.XPosition, Y = 30 },
            new Common.Size() { Width = 100, Height = 100},
            TURN_DURATION);
    }

    #endregion
}
