using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Microsoft.Extensions.Logging;
using EyeXCore = Tobii.Gaze.Core;
using Proto = global::Gaze;

namespace Server.TobiiEyeX;

internal class TobiiEyeXService :
    Proto.Dispatcher.DispatcherBase,
    ITelemetryService
{
    public bool IsAvailable() => _isAvailable;

    public XModalApi.ISource[] XModalSources { get; }

    public TobiiEyeXService(ILoggerFactory loggerFactory) : base()
    {
        _logger = loggerFactory.CreateLogger("EYEX");

        XModalSources = _xmodalSources;

        try
        {
            _eyeX = new EyeX(_logger);
            _isAvailable = true;

            if (_eyeX.IsValid)
            {
                //_eyeX.Tracker?.GazeData += EyeX_GazeData;
                _eyeX.PosStream?.Next += EyeX_Pos;
                _eyeX.GazeStream?.Next += EyeX_Gaze;
                _eyeX.StatusChanged += EyeX_StatusChanged;

                _isConnected = _eyeX.IsConnected;
                _isCalibrating = _eyeX.IsCalibrating;
                _isCalibrated = _eyeX.IsCalibrated;
                _isTracking = _eyeX.IsTracking;

                _baseService = new(_logger, _xmodalSources);
            }
            else
            {
                _eyeX.Dispose();
                _eyeX = null;
            }
        }
        catch (Exception)
        {
            _logger.LogError("Cannot start the service");
        }
    }

    public void Dispose()
    {
        _eyeX?.Dispose();
        _baseService?.Dispose();

        _eyeX = null;

        GC.SuppressFinalize(this);
    }

    public override Task<Common.Bool> IsAvailable(
        Empty request,
        ServerCallContext context)
    {
        return Common.Awaitable.From(IsAvailable());
    }

    public override Task<Common.Bool> IsStreamingData(
        Empty request,
        ServerCallContext context)
    {
        return Common.Awaitable.From(_baseService?.IsSending == true);
    }

    public override Task<Common.Bool> IsLogging(
        Empty request,
        ServerCallContext context)
    {
        return Common.Awaitable.From(_baseService?.IsLogging == true);
    }

    public override Task<Common.Bool> IsConnected(
        Empty request,
        ServerCallContext context)
    {
        return Common.Awaitable.From(_isConnected);
    }

    public override Task<Common.Bool> IsCalibrating(
        Empty request,
        ServerCallContext context)
    {
        return Common.Awaitable.From(_isCalibrating);
    }

    public override Task<Common.Bool> IsCalibrated(
        Empty request,
        ServerCallContext context)
    {
        return Common.Awaitable.From(_isCalibrated);
    }

    public override Task<Common.Bool> IsTracking(
        Empty request,
        ServerCallContext context)
    {
        return Common.Awaitable.From(_isTracking);
    }

    public override Task<Empty> Start(
        Empty request,
        ServerCallContext context)
    {
        _baseService?.Start();
        return Common.Awaitable.Empty;
    }

    public override Task<Empty> Stop(
        Empty request,
        ServerCallContext context)
    {
        _baseService?.Stop();
        return Common.Awaitable.Empty;
    }

    public override Task<Common.Bool> SetLogFileName(
        Common.String request,
        ServerCallContext context)
    {
        if (_baseService == null)
            return Common.Awaitable.False;

        return _baseService.SetLogFileName(request.Value);
    }

    public override async Task ReadData(
        Empty request,
        IServerStreamWriter<Proto.Sample> responseStream,
        ServerCallContext context)
    {
        if (_eyeX == null || _baseService == null)
            return;

        _eyeX.Tracker?.StartTracking();

        await _baseService.ReadData(request, responseStream, context, 3);

        _eyeX.Tracker?.StopTracking();
    }

    public override async Task ReadEvents(
        Empty request,
        IServerStreamWriter<Proto.Event> responseStream,
        ServerCallContext context)
    {
        if (_baseService == null)
            return;

        await _baseService.ReadEvents(request, responseStream, context);
    }


    #region Internal

    readonly static int SCREEN_WIDTH = 
        GetSystemMetrics(SystemMetric.SM_CXSCREEN);
    readonly static int SCREEN_HEIGHT =
        GetSystemMetrics(SystemMetric.SM_CYSCREEN);

    const string XMODAL_SOURCE_TYPE = "eyex";

    XModalSource<Proto.Sample>[] _xmodalSources = [
        new(XMODAL_SOURCE_TYPE, "x", -100, 2000, s => (float)s.EyeX),
        new(XMODAL_SOURCE_TYPE, "y", -100, 1400, s => (float)s.EyeY),
    ];

    readonly ILogger _logger;
    readonly Tools.TelemetryService<Proto.Sample, Proto.Event>? _baseService;
    readonly Proto.Sample _sample = new();
    readonly bool _isAvailable = false;

    EyeX? _eyeX;

    bool _isConnected = false;
    bool _isCalibrating = false;
    bool _isCalibrated = false;
    bool _isTracking = false;

    // Event handlers

    private void EyeX_Pos(object? sender, EyeXFramework.EyePositionEventArgs e)
    {
        lock (_sample)
        {
            _sample.CamXL = e.LeftEye.X;
            _sample.CamYL = e.LeftEye.Y;
            _sample.CamXR = e.RightEye.X;
            _sample.CamYR = e.RightEye.Y;
        };
    }

    private void EyeX_Gaze(object? sender, EyeXFramework.GazePointEventArgs e)
    {
        lock (_sample)
        {
            _sample.Timestamp = e.Timestamp;
            _sample.EyeX = e.X;
            _sample.EyeY = e.Y;

            _baseService?.Publish(_sample);
        }
    }

    private void EyeX_GazeData(object? sender, EyeXCore.GazeDataEventArgs e)
    {
        EyeXCore.Point2D left, right;
        double x = 0, y = 0;

        Proto.Sample.Types.Eye validEye = Proto.Sample.Types.Eye.None;

        switch (e.GazeData.TrackingStatus)
        {
            case EyeXCore.TrackingStatus.BothEyesTracked:
                left = new EyeXCore.Point2D(
                    e.GazeData.Left.GazePointOnDisplayNormalized.X,
                    e.GazeData.Left.GazePointOnDisplayNormalized.Y
                );
                right = new EyeXCore.Point2D(
                    e.GazeData.Right.GazePointOnDisplayNormalized.X,
                    e.GazeData.Right.GazePointOnDisplayNormalized.Y
                );
                validEye = Proto.Sample.Types.Eye.Both;
                x = (left.X + right.X) / 2;
                y = (left.Y + right.Y) / 2;
                break;

            case EyeXCore.TrackingStatus.OnlyLeftEyeTracked:
            case EyeXCore.TrackingStatus.OneEyeTrackedProbablyLeft:
            case EyeXCore.TrackingStatus.OneEyeTrackedUnknownWhich:
                left = new EyeXCore.Point2D(
                    e.GazeData.Left.GazePointOnDisplayNormalized.X,
                    e.GazeData.Left.GazePointOnDisplayNormalized.Y
                );
                right = new EyeXCore.Point2D(0.0, 0.0);
                validEye = Proto.Sample.Types.Eye.Left;
                x = left.X;
                y = left.Y;
                break;

            case EyeXCore.TrackingStatus.OnlyRightEyeTracked:
            case EyeXCore.TrackingStatus.OneEyeTrackedProbablyRight:
                left = new EyeXCore.Point2D(0.0, 0.0);
                right = new EyeXCore.Point2D(
                    e.GazeData.Right.GazePointOnDisplayNormalized.X,
                    e.GazeData.Right.GazePointOnDisplayNormalized.Y
                );
                validEye = Proto.Sample.Types.Eye.Right;
                x = right.X;
                y = right.Y;
                break;

            default:
                left = right = new EyeXCore.Point2D(0.0, 0.0);
                break;
        }

        lock (_sample)
        {
            _sample.ValidEye = validEye;
            _sample.EyeXL = left.X * SCREEN_WIDTH;
            _sample.EyeYL = left.Y * SCREEN_HEIGHT;
            _sample.EyeXR = right.X * SCREEN_WIDTH;
            _sample.EyeYR = right.Y * SCREEN_HEIGHT;
            if (_sample.EyeX == 0)
            {
                _sample.EyeX = x * SCREEN_WIDTH;
                _sample.EyeY = y * SCREEN_HEIGHT;
            }
        }

        _baseService?.Publish(_sample);
    }

    private void EyeX_StatusChanged(object? sender, EventArgs e)
    {
        if (_eyeX == null)
            return;

        if (_isConnected != _eyeX.IsConnected ||
            _isCalibrating != _eyeX.IsCalibrating ||
            _isCalibrated != _eyeX.IsCalibrated ||
            _isTracking != _eyeX.IsTracking)
        {
            _isConnected = _eyeX.IsConnected;
            _isCalibrating = _eyeX.IsCalibrating;
            _isCalibrated = _eyeX.IsCalibrated;
            _isTracking = _eyeX.IsTracking;

            _baseService?.Publish(new Proto.Event()
            {
                Status = new Proto.Status()
                {
                    IsConnected = _isConnected,
                    IsCalibrating = _isCalibrating,
                    IsCalibrated = _isCalibrated,
                    IsTracking = _isTracking
                }
            });
        }
    }

    #endregion

    #region WinAPI

    enum SystemMetric
    {
        SM_CXSCREEN = 0,
        SM_CYSCREEN = 1,
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern int GetSystemMetrics(SystemMetric smIndex);

    #endregion
}