using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Microsoft.Extensions.Options;

namespace GrpcClients;

public sealed class LeapMotionClient :
    Client<LeapMotion.Dispatcher.DispatcherClient, LeapMotion.Event>,
    IStreammable
{
    public event EventHandler<bool>? ConnectionChanged;
    public event EventHandler<bool>? HandVisibilityChanged;
    public event EventHandler<bool>? HandProximityChanged;
    public event EventHandler<LeapMotion.Sample>? HandLocationChanged;

    public bool IsConnected => _isConnected;
    public bool IsStreamingData => _isStreamingData;
    public bool IsLogging => _isLogging;

    public LeapMotionClient(IOptions<GrpcSettings> appSettings)
        : base(appSettings, (int)Common.Ports.LeapMotion)
    {
        _client = new LeapMotion.Dispatcher.DispatcherClient(_channel);
    }

    public override void Dispose()
    {
        _eventsCall?.Dispose();
        _dataCall?.Dispose();

        base.Dispose();
    }

    public void Start()
    {
        if (!_isAvailable)
            return;

        _isStreamingData = true;
        _ = _client.Start(new Empty());
    }

    public void Stop()
    {
        if (!_isAvailable)
            return;

        _isStreamingData = false;
        _ = _client.Stop(new Empty());
    }

    public void UpdateLoggingSettings(string? filename = "leap.tsv")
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

    public void Configure(LeapMotion.ConfigType config)
    {
        if (!_isAvailable)
            return;

        if (config != LeapMotion.ConfigType.Custom)
            _client.Configure(new LeapMotion.Configuration()
            {
                Config = config
            });
    }

    public void Configure(
        Common.Vector proximityBoxCorner1,
        Common.Vector proximityBoxCorner2)
    {
        if (!_isAvailable)
            return;

        _client.Configure(new LeapMotion.Configuration()
        {
            Config = LeapMotion.ConfigType.Custom,
            ProximityBoxCorner1 = proximityBoxCorner1,
            ProximityBoxCorner2 = proximityBoxCorner2
        });
    }

    public void Configure(
        Common.Vector proximityBoxCorner1,
        Common.Vector proximityBoxCorner2,
        Common.Vector translation,
        Common.Vector scale)
    {
        if (!_isAvailable)
            return;

        _client.Configure(new LeapMotion.Configuration()
        {
            Config = LeapMotion.ConfigType.Custom,
            ProximityBoxCorner1 = proximityBoxCorner1,
            ProximityBoxCorner2 = proximityBoxCorner2,
            Translation = translation,
            Scale = scale
        });
    }

    #region Internal

    AsyncServerStreamingCall<LeapMotion.Sample>? _dataCall;

    protected override void Initialize()
    {
        _isAvailable = _client.IsAvailable(new Empty()).Value;
        if (_isAvailable)
        {
            _isConnected = _client.IsConnected(new Empty()).Value;
            _isStreamingData = _client.IsStreamingData(new Empty()).Value;
            _isLogging = _client.IsLogging(new Empty()).Value;

            _ = ReadData();
            _ = ReadEvents();
        }
    }

    private async Task ReadData()
    {
        try
        {
            _dataCall = _client.ReadData(new Empty());
            var responseStream = _dataCall.ResponseStream;

            while (await responseStream.MoveNext(_dataCts.Token))
            {
                var data = responseStream.Current;

                HandLocationChanged?.Invoke(this, data);
            }
        }
        catch (RpcException ex)
        {
            LogException(ex);
        }
        finally
        {
            _dataCall = null;
        }
    }

    protected override IAsyncStreamReader<LeapMotion.Event> GetEventStream()
    {
        _eventsCall = _client.ReadEvents(new Empty());
        return _eventsCall.ResponseStream;
    }

    protected override bool HandleEvent(LeapMotion.Event evt)
    {
        switch (evt.ValueCase)
        {
            case LeapMotion.Event.ValueOneofCase.IsConnected:
                _isConnected = evt.IsConnected;
                ConnectionChanged?.Invoke(this, _isConnected);
                if (!_isConnected)
                {
                    HandVisibilityChanged?.Invoke(this, false);
                    HandProximityChanged?.Invoke(this, false);
                }
                break;
            case LeapMotion.Event.ValueOneofCase.IsHandVisible:
                HandVisibilityChanged?.Invoke(this, evt.IsHandVisible);
                break;
            case LeapMotion.Event.ValueOneofCase.IsHandClose:
                HandProximityChanged?.Invoke(this, evt.IsHandClose);
                break;
            default:
                return false;
        }

        return true;
    }

    #endregion
}