namespace Server;

internal class XModalSource<T>(
    string type,
    string name,
    float min,
    float max,
    Func<T, float?> valueSelector)
    : XModalApi.ISource
{
    public string Type => type;
    public string Channel => name;
    public float Min => min;
    public float Max => max;
    public string Address { get; set; } = string.Empty;   // to be set by the X-Modal client when the channel is attached

    public event EventHandler<float[]>? ValueChanged;

    public void Publish(float value)
    {
        ValueChanged?.Invoke(this, [value]);
    }

    public void Publish(T sample)
    {
        var value = _valueSelector(sample);
        if (value != null)
            ValueChanged?.Invoke(this, [(float)value]);
    }

    readonly Func<T, float?> _valueSelector = valueSelector;
}

