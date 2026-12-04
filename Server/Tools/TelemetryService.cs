using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Microsoft.Extensions.Logging;
using System.Threading.Channels;
using Channel = System.Threading.Channels.Channel;

namespace Server.Tools;

internal class TelemetryService<T, U> : Service<U>
    where T : class, Common.ILoggable, IDeepCloneable<T>
{
    public bool IsSending { get; private set; } = false;
    public bool IsLogging => _fileLogger.IsLogging;

    public T? LastData => _data;

    public TelemetryService(
        ILogger logger,
        XModalSource<T>[] xmodalSources,
        bool useXModalDataTimer = false) : 
        base(logger)
    {
        _xmodalSources = xmodalSources;
        _useXModalDataTimer = useXModalDataTimer;

        _timer.AutoReset = true;
        _timer.Elapsed += (s, e) =>
        {
            if (_data != null)
                foreach (var source in _xmodalSources)
                    source.Publish(_data);
        };
    }

    public void Publish(T data)
    {
        _channel.Writer.TryWrite(data);

        if (_useXModalDataTimer)
        {
            _data = data.Clone();
        }
        else if (IsSending)
        {
            foreach (var source in _xmodalSources)
                source.Publish(data);
        }
    }

    public void Start()
    {
        if (!IsSending)
        {
            _logger.LogInformation("Data streaming started");
            IsSending = true;

            if (_useXModalDataTimer)
                _timer.Start();
        }
    }

    public void Stop()
    {
        if (IsSending)
        {
            _logger.LogInformation("Data streaming stopped");
            IsSending = false;

            if (_useXModalDataTimer)
                _timer.Stop();
        }
    }

    public Task<Common.Bool> SetLogFileName(string name)
    {
        return TelemetryHelper.SetLogFileName(name, _fileLogger, _logger);
    }

    public async Task ReadData(
        Empty request,
        IServerStreamWriter<T> responseStream,
        ServerCallContext context,
        int loggingDecimals)
    {
        if (_isReading)
            return;

        _logger.LogInformation("Data reading: started");
        _isReading = true;

        try
        {
            await foreach (var data in _channel.Reader.ReadAllAsync(context.CancellationToken))
            {
                if (IsSending)
                {
                    await responseStream.WriteAsync(data);
                    _fileLogger.Add(data.ToStringArray(loggingDecimals));
                }
            }
        }
        catch (Exception)
        { }
        finally
        {
            _logger.LogInformation("Data reading: stopped");
            _isReading = false;
        }
    }

    public override void Dispose()
    {
        _fileLogger.Dispose();
        _timer.Dispose();

        base.Dispose();
    }

    #region Internal

    readonly Channel<T> _channel = Channel.CreateUnbounded<T>();
    readonly FileLogger _fileLogger = new();
    readonly XModalSource<T>[] _xmodalSources;
    readonly System.Timers.Timer _timer = new(30);
    readonly bool _useXModalDataTimer;

    T? _data;

    bool _isReading = false;

    #endregion
}
