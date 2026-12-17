using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Microsoft.Extensions.Logging;
using SharpDX.DirectInput;
using Proto = global::Pointing;

namespace Server.Pointing;

internal class PointingService : 
    Proto.Dispatcher.DispatcherBase, 
    ITelemetryService
{
    public bool IsAvailable() => true;

    public XModalApi.ISource[] XModalSources { get; }

    public PointingService(ILoggerFactory loggerFactory) : base()
    {
        _logger = loggerFactory.CreateLogger("PNTG");

        _xmodalSources = [
            new(XMODAL_SOURCE_TYPE, "x", -1, 1, s => (float)s.Point.X),
            new(XMODAL_SOURCE_TYPE, "y", -1, 1, s => (float)s.Point.Y),
            new(XMODAL_SOURCE_TYPE, "z", -1, 1, s => (float)s.Point.Z),
            new(XMODAL_SOURCE_TYPE, "rx", -1, 1, s => (float)s.Rotation.X),
            new(XMODAL_SOURCE_TYPE, "ry", -1, 1, s => (float)s.Rotation.Y),
            new(XMODAL_SOURCE_TYPE, "rz", -1, 1, s => (float)s.Rotation.Z),
            new(XMODAL_SOURCE_TYPE, "pov", 0, 360, GetPovValue),
            new(XMODAL_SOURCE_TYPE, "slider", 0, 1, s => s.Sliders.Count > 0 ? (float)s.Sliders[0].Value : 0),
            new(XMODAL_SOURCE_TYPE, "button_1", 0, 1, GetButtonValue(0)),
            new(XMODAL_SOURCE_TYPE, "button_2", 0, 1, GetButtonValue(1)),
            new(XMODAL_SOURCE_TYPE, "button_3", 0, 1, GetButtonValue(2)),
            new(XMODAL_SOURCE_TYPE, "button_4", 0, 1, GetButtonValue(3)),
            new(XMODAL_SOURCE_TYPE, "button_5", 0, 1, GetButtonValue(4)),
            new(XMODAL_SOURCE_TYPE, "button_6", 0, 1, GetButtonValue(5)),
            new(XMODAL_SOURCE_TYPE, "button_7", 0, 1, GetButtonValue(6)),
            new(XMODAL_SOURCE_TYPE, "button_8", 0, 1, GetButtonValue(7)),
            new(XMODAL_SOURCE_TYPE, "button_9", 0, 1, GetButtonValue(8)),
            new(XMODAL_SOURCE_TYPE, "button_10", 0, 1, GetButtonValue(9)),
            new(XMODAL_SOURCE_TYPE, "button_11", 0, 1, GetButtonValue(10)),
            new(XMODAL_SOURCE_TYPE, "button_12", 0, 1, GetButtonValue(11)),
        ];

        XModalSources = _xmodalSources;

        try
        {
            foreach (var device in Controller.ListDevices(DeviceType.Mouse))
                _logger.LogInformation("Found a mouse {device}", device.ProductName);
            foreach (var device in Controller.ListDevices(DeviceType.Joystick))
                _logger.LogInformation("Found a joystick {device}", device.ProductName);
            foreach (var device in Controller.ListDevices(DeviceType.Gamepad))
                _logger.LogInformation("Found a gamepad {device}", device.ProductName);

            _baseService = new(_logger, _xmodalSources);
        }
        catch (Exception)
        {
            _logger.LogError("Cannot start the service");
        }
    }

    public void Dispose()
    {
        _controller?.Dispose();
        _baseService?.Dispose();

        _controller = null;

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

    public override Task<Proto.Devices> GetDevices(
        Proto.DeviceRequest request,
        ServerCallContext context)
    {
        var type = ToDirectInputType(request.Type);
        var devices = Controller.ListDevices(type);

        var result = new Proto.Devices();
        foreach (var device in devices)
        {
            result.Items.Add(new Proto.Device()
            {
                Type = request.Type,
                Name = device.ProductName.Equals(request.Type.ToString())
                    ? string.Empty          // Mouse will be simply "Mouse", so lets not have it as a name, only as a type
                    : device.ProductName
            });
        }

        return Task.FromResult(result);
    }

    public override Task<Common.Bool> SetDevice(
        Proto.Device request,
        ServerCallContext context)
    {
        var type = ToDirectInputType(request.Type);
        var result = Controller.Has(type);

        if (result)
        {
            _logger.LogInformation("Connected to {device}", 
                string.IsNullOrEmpty(request.Name)
                    ? request.Type.ToString()
                    : request.Name
                );

            _controller?.Dispose();
            _controller = request.Type switch
            {
                Proto.DeviceType.Mouse => new Mouse(),
                Proto.DeviceType.Joystick => new Joystick(request.Name),
                Proto.DeviceType.Gamepad => new Gamepad(request.Name),
                _ => throw new NotImplementedException()
            };
            _controller.Data += Device_Data;
            _controller.Disconnected += Device_Disconnected;
        }

        return Common.Awaitable.From(result);
    }

    public override Task<Proto.Device> GetCurrentDevice(
        Empty request,
        ServerCallContext context)
    {
        if (_controller == null)
            return Task.FromResult(new Proto.Device()
            {
                Type = Proto.DeviceType.None,
                Name = string.Empty
            });

        return Task.FromResult(new Proto.Device()
        {
            Type = _controller.Type switch
            {
                DeviceType.Mouse => Proto.DeviceType.Mouse,
                DeviceType.Joystick => Proto.DeviceType.Joystick,
                DeviceType.Gamepad => Proto.DeviceType.Gamepad,
                _ => throw new NotImplementedException()
            },
            Name = _controller.Name
        });
    }

    public override Task<Empty> Start(
        Empty request,
        ServerCallContext context)
    {
        if (_baseService?.IsSending == false)
        {
            _controller?.Reset();
            _baseService.Start();
        }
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

        _controller?.Reset();

        return _baseService.SetLogFileName(request.Value);
    }

    public override async Task ReadData(
        Empty request,
        IServerStreamWriter<Proto.Data> responseStream,
        ServerCallContext context)
    {
        if (_baseService == null)
            return;

        await _baseService.ReadData(request, responseStream, context, 3);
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

    const string XMODAL_SOURCE_TYPE = "pointing";

    XModalSource<Proto.Data>[] _xmodalSources;

    readonly ILogger _logger;
    readonly Tools.TelemetryService<Proto.Data, Proto.Event>? _baseService;

    Controller? _controller;

    float _povValue = -1f;
    bool[] _isButtonPressed = new bool[12];

    private static DeviceType ToDirectInputType(Proto.DeviceType type) =>
        type switch
        {
            Proto.DeviceType.Mouse => DeviceType.Mouse,
            Proto.DeviceType.Joystick => DeviceType.Joystick,
            Proto.DeviceType.Gamepad => DeviceType.Gamepad,
            _ => throw new NotImplementedException()
        };

    private float? GetPovValue(Proto.Data data)
    {
        if (data.PointOfViews.Count > 0)
            _povValue = data.PointOfViews[0].IsPressed ?
                (float)data.PointOfViews[0].Degrees : -1;
        return _povValue;
    }

    private Func<Proto.Data, float?> GetButtonValue(int buttonId)
    {
        return (Proto.Data data) =>
        {
            var button = data.Buttons.FirstOrDefault(b => b.Id == buttonId);
            if (button != null)
                _isButtonPressed[buttonId] = button.IsPressed;
            return _isButtonPressed[buttonId] ? 1.0f : 0.0f;
        };
    }

    // Event handlers

    private void Device_Data(object? sender, Proto.Data data)
    {
        _baseService?.Publish(data);
    }

    private void Device_Disconnected(object? sender, EventArgs e)
    {
        _baseService?.Publish(new Proto.Event() {
            IsConnected = false
        });
    }

    #endregion
}