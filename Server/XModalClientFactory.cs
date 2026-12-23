using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Server;

internal static class XModalClientFactory
{
    public static XModalApi.XModalWsClient? Create(
        ServiceProvider serviceProvider,
        IReadOnlyList<IService> services)
    {
        var telemetryServices = services
            .Where(s => s is ITelemetryService)
            .Cast<ITelemetryService>();

        XModalApi.XModalWsClient? xmodalClient = null;

        if (telemetryServices.Count() > 0)
        {
            var loggerFactory = serviceProvider.GetRequiredService<ILoggerFactory>();
            _logger = loggerFactory.CreateLogger("XMDL");

            var xmodalSettings = serviceProvider.GetRequiredService<XModalSettings>();
            xmodalClient = xmodalSettings.ClientMode switch
            {
                XModalClientMode.Dynamic => InitializeXModalDynamicClient(telemetryServices),
                XModalClientMode.Static => InitializeXModalStaticClient(telemetryServices),
                _ => throw new Exception($"Unknown X-Modal client mode: {xmodalSettings.ClientMode}")
            };
        }

        return xmodalClient;
    }

    #region Internal

    static ILogger? _logger;

    private static XModalApi.StaticClient InitializeXModalStaticClient(
        IEnumerable<ITelemetryService> telemetryServices)
    {
        var xsc = new XModalApi.StaticClient("TuniLab", "tunilab", "1.0");

        xsc.Ready += (s, e) =>
        {
            _logger?.LogInformation("{xmclient} X-Modal client got ID = {deviceId}.", xsc.Label, xsc.DeviceId);

            foreach (var ts in telemetryServices)
            {
                foreach (var source in ts.XModalSources)
                {
                    _logger?.LogInformation("{xmclient} X-Modal input node created: {deviceType}/{type}/{channel}",
                        xsc.Label, xsc.DeviceType, source.Type, source.Channel);
                    xsc.AttachSource(source);
                }
            }
        };

        xsc.Error += (s, e) =>
        {
            _logger?.LogError("{xmclient} X-Modal client error: {error}", xsc.Label, e);
        };

        xsc.Disconnected += (s, e) =>
        {
            _logger?.LogInformation("{xmclient} X-Modal client disconnected" +
                (e == XModalApi.DisconnectionReason.StoppedFromServer ? " by server" : ""),
                xsc.Label);
        };

        return xsc;
    }

    private static XModalApi.LiveInput InitializeXModalDynamicClient(
        IEnumerable<ITelemetryService> telemetryServices)
    {
        var xdc = new XModalApi.LiveInput("TuniLabLive", "tunilablive", "1.0");

        foreach (var ts in telemetryServices)
        {
            foreach (var source in ts.XModalSources)
            {
                _logger?.LogInformation("{xmclient} X-Modal input node created: {deviceType}/{type}/{channel}",
                    xdc.Label, xdc.DeviceType, source.Type, source.Channel);
                var liveParameter = new XModalApi.LiveParameter(
                    $"{source.Type}_{source.Channel}",
                    $"{source.Type} {source.Channel}",
                    source.Min, source.Max);
                source.ValueChanged += (s, e) =>
                {
                    liveParameter.Set(e[0]);
                };
                xdc.AddChannel(liveParameter);
            }
        }

        xdc.Ready += (s, e) =>
        {
            _logger?.LogInformation("{xmclient} X-Modal client got ID = {deviceId}.", xdc.Label, xdc.DeviceId);
            _logger?.LogInformation("{xmclient} X-Modal client OSC prefix = {prefix}", xdc.Label, xdc.OscPrefix);
        };

        xdc.Error += (s, e) =>
        {
            _logger?.LogError("{xmclient} X-Modal client error: {error}", xdc.Label, e);
        };

        xdc.Disconnected += (s, e) =>
        {
            _logger?.LogInformation("{xmclient} X-Modal client disconnected" +
                (e == XModalApi.DisconnectionReason.StoppedFromServer ? " by server" : ""),
                xdc.Label);
        };

        return xdc;
    }

    #endregion
}
