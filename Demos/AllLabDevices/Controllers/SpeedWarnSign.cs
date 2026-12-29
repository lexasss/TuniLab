using GrpcClients;

namespace AllLabDevices.Controllers;

internal class SpeedWarnSign : IController
{
    public static Type[] RequiredGrpcClients => [
        typeof(CarlaTelClient),
        typeof(ScreenClient)
    ];

    public static string[] RequiredMediaFiles => [
        WARNING_SIGN_FILENAME,
        CRITICAL_SIGN_FILENAME
    ];

    public SpeedWarnSign(
        CarlaTelClient carla,
        ScreenClient screen)
    {
        _screen = screen;

        var screens = _screen.GetScreens().Items.ToArray();
        _leftMirror = screens.FirstOrDefault(item => item.Name == "Right mirror") ?? screens.FirstOrDefault();

        _screen.MediaHidden += (s, e) =>
        {
            _mediaId = null;
        }; 

        carla.DataUpdated += (s, e) =>
        {
            if (_leftMirror == null)
                return;
            if (!_canShowMedia)
                return;

            if (e.Values.TryGetValue("speed", out float speed))
            {
                var newSignState = CalculateSignState(speed);
                if (newSignState != _lastSignState)
                {
                    if (newSignState == SingState.Critical)
                    {
                        _ = Show(CRITICAL_SIGN_FILENAME);
                    }
                    else if (newSignState == SingState.Warning && _lastSignState == SingState.None)
                    {
                        _ = Show(WARNING_SIGN_FILENAME);
                    }
                    else
                    {
                        _ = Show(null);
                    }

                    _lastSignState = newSignState;
                }
            }
        };
    }

    #region Internal

    enum SingState
    {
        None,
        Warning,
        Critical
    }

    const string WARNING_SIGN_FILENAME = "warning-sign.png";
    const string CRITICAL_SIGN_FILENAME = "critical-sign.png";

    const float WARNING_SPEED_THRESHOLD = 15f;
    const float CRITICAL_SPEED_THRESHOLD = 19f;
    const float HISTERESIS = 1f;

    readonly ScreenClient _screen;

    Screen.Screen? _leftMirror;
    SingState _lastSignState = SingState.None;
    string? _mediaId;
    bool _canShowMedia = true;

    private SingState CalculateSignState(float speed)
    {
        if (_lastSignState == SingState.Critical)
            return GetSignState(speed, criticalSpeedThreshold: CRITICAL_SPEED_THRESHOLD - HISTERESIS);
        else if (_lastSignState == SingState.Warning)
            return GetSignState(speed, warningSpeedThreshold: WARNING_SPEED_THRESHOLD - HISTERESIS);
        else
            return GetSignState(speed);
    }

    private SingState GetSignState(
        float speed,
        float warningSpeedThreshold = WARNING_SPEED_THRESHOLD,
        float criticalSpeedThreshold = CRITICAL_SPEED_THRESHOLD)
    {
        if (speed >= criticalSpeedThreshold)
            return SingState.Critical;
        else if (speed >= warningSpeedThreshold)
            return SingState.Warning;
        else
            return SingState.None;
    }

    private async Task Show(string? filename)
    {
        if (_leftMirror == null)
            return;

        _canShowMedia = false;

        if (_mediaId != null)
        {
            _screen.Hide(_mediaId);
            _mediaId = null;
        }

        while (_mediaId != null)
        {
            await Task.Delay(20);
        }

        if (filename != null)
        {
            _mediaId = await _screen.Show(
                filename,
                _leftMirror.Id,
                new Common.Point() { X = 1000, Y = 50 },
                new Common.Size() { Width = 200, Height = 175},
                5000);
        }

        _canShowMedia = true;
    }

    #endregion
}
