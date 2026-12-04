using System.Text.Json;

namespace XModalApi;

public class LiveInput(
    string label,
    string deviceType,
    string version,
    string bridgeIp = "127.0.0.1")
    : Live(label, deviceType, version, bridgeIp)
{
    /// <summary>
    /// Direct method to publish channel value. Note that parameter value can also be published by calling its `Set` method
    /// </summary>
    /// <param name="name">Parameter to publish</param>
    /// <param name="value">Value to publish</param>
    public async Task PublishAsync(string name, double value)
    {
        if (!_params.ContainsKey(name)
            || !IsConnected
            || OscPrefix == null)
            return;

        await SendAsync(new
        {
            type = "osc_broadcast",
            address = $"{OscPrefix}/{name}",
            args = new[] { value }
        });
    }

    /// <summary>
    /// Override to add a channel and automatically publish its value when it changes. 
    /// Note that parameter value can also be published directly by calling `PublishAsync` method
    /// </summary>
    /// <param name="param">The parameter to add</param>
    public override void AddChannel(LiveParameter param)
    {
        base.AddChannel(param);
        param.ValueChanged += async (s, v) => await PublishAsync(param.Name, v);
    }

    #region Abstract

    protected override string AnnounceType => "input";
    protected override string AnnounceExtraName => "channels";

    protected override void HandleMessage(string type, JsonElement data)
    {
        // do nothing: this is input device, we don't expect to receive messages from the bridge
    }

    #endregion
}
