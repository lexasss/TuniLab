using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Microsoft.Extensions.Options;

namespace GrpcClients;

public sealed class SmartEyeClient :
    Client<SmartEye.Dispatcher.DispatcherClient, SmartEye.Event>,
    IStreammable
{
    public event EventHandler<bool>? ConnectionChanged;
    public event EventHandler<SmartEye.Intersection>? IntersectionChanged;

    public bool IsConnected => _isConnected;
    public bool IsStreamingData => _isStreamingData;
    public bool IsLogging => _isLogging;

    public SmartEyeClient(IOptions<GrpcSettings> appSettings)
        : base(appSettings, (int)Common.Ports.SmartEye)
    {
        _client = new SmartEye.Dispatcher.DispatcherClient(_channel);
    }

    public override void Dispose()
    {
        _eventsCall?.Dispose();

        base.Dispose();
    }

    public void Start()
    {
        if (!_isAvailable)
            return;

        _ = _client.Start(new Empty());
    }

    public void Stop()
    {
        if (!_isAvailable)
            return;

        _ = _client.Stop(new Empty());
    }

    public void UpdateLoggingSettings(string? filename = "se.tsv")
    {
        if (!_isAvailable)
            return;

        var isLoggingEnabled = !string.IsNullOrEmpty(filename);

        if (_isLogging != isLoggingEnabled)
        {
            _isLogging = _client.SetLogFileName(new Common.String(
                filename ?? string.Empty
            )).Value;
        }
    }

    public async Task<bool> ConnectAsync(
        string ip, 
        bool useFilteredData = true,
        SmartEye.IntersectionSource intersectionSource = SmartEye.IntersectionSource.Gaze,
        SmartEye.PlaneMappingMode mappingMode = SmartEye.PlaneMappingMode.Closest)
    {
        if (!_isAvailable)
            return false;

        var result = await _client.ConnectAsync(new SmartEye.Configuration()
        {
            Ip = ip,
            Port = SmartEye.Constants.DefaultPort,
            IntersectionSource = intersectionSource,
            UseFilteredData = useFilteredData,
            PlaneMappingMode = mappingMode
        });
        return result.Value;
    }

    #region Internal

    protected override void Initialize()
    {
        _isAvailable = _client.IsAvailable(new Empty()).Value;
        if (_isAvailable)
        {
            _isConnected = _client.IsConnected(new Empty()).Value;
            _isStreamingData = _client.IsStreamingData(new Empty()).Value;
            _isLogging = _client.IsLogging(new Empty()).Value;

            _ = ReadEvents();
        }
    }

    protected override IAsyncStreamReader<SmartEye.Event> GetEventStream()
    {
        _eventsCall = _client.ReadEvents(new Empty());
        return _eventsCall.ResponseStream;
    }

    protected override bool HandleEvent(SmartEye.Event evt)
    {
        switch (evt.ValueCase)
        {
            case SmartEye.Event.ValueOneofCase.IsConnected:
                _isConnected = evt.IsConnected;
                ConnectionChanged?.Invoke(this, _isConnected);
                if (!_isConnected)
                {
                    // 
                }
                break;
            case SmartEye.Event.ValueOneofCase.Intersection:
                IntersectionChanged?.Invoke(this, evt.Intersection);
                break;
            case SmartEye.Event.ValueOneofCase.Intersections:
                // it was not configured for this event to receive
                break;
            default:
                return false;
        }

        return true;
    }

    #endregion
}