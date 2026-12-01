using GrpcClients;

namespace BeltsBrakes.Controllers;

internal class CarTurnLights : IController
{
    public static Type[] RequiredGrpcClients => [
        typeof(SoundPlayerClient),
        typeof(ScreenClient),
        typeof(DrivingClient)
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
            if (e.StartsWith(SOUND_NAME))
            {
                _isPlayingTurnSignalSound = false;
            }
        };

        var screens = _screen.GetScreens().Items.ToArray();
        _mainScreen = screens.FirstOrDefault(item => item.Name == "Windshield") ?? screens.FirstOrDefault();

        _screen.MediaHidden += (s, e) =>
        {
            _mediaId = null;
        };
    }

    public void Dispose()
    {
        _screen.Hide(null);
        _screen.Dispose();
        _soundPlayer.Dispose();
        _driving.Dispose();

        GC.SuppressFinalize(this);
    }

    #region Internal

    enum Direction { Left, Right }

    const string SOUND_NAME = "car_turn_signal";
    const string LIGHT_FILENAME = "car_turn_signal.png";
    readonly Dictionary<Direction, float> _turnSignLocation = new() {
        { Direction.Left, 100 },
        { Direction.Right, 1000 },
    };

    readonly SoundPlayerClient _soundPlayer;
    readonly ScreenClient _screen;
    readonly DrivingClient _driving;

    Screen.Screen? _mainScreen;
    string? _mediaId;

    bool _isLeftPaddlePressed = false;
    bool _isRightPaddlePressed = false;
    bool _isPlayingTurnSignalSound = false;

    private void PlayTurnSignal()
    {
        if (_isPlayingTurnSignalSound)
            _soundPlayer.Stop();

        _soundPlayer.DeviceId = string.Empty; // default device
        _ = _soundPlayer.PlayFile(new SoundPlayer.FileDescription
        {
            Filename = $"{SOUND_NAME}.mp3"
        });
        _isPlayingTurnSignalSound = true;
    }

    private async Task ShowTurnLight(Direction direction)
    {
        if (_mainScreen == null)
            return;

        if (_mediaId != null)
        {
            _screen.Hide(_mediaId);
            _mediaId = null;
        }

        while (_mediaId != null)
        {
            await Task.Delay(20);
        }

        var x = _turnSignLocation[direction];
        _mediaId = await _screen.Show(
            LIGHT_FILENAME,
            _mainScreen.Id,
            new Common.Point() { X = x, Y = 850 },
            new Common.Size() { Width = 100, Height = 100},
            2000);
    }

    #endregion
}
