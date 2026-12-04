namespace XModalApi;

public interface ISource
{
    string Type { get; }
    string Channel { get; }
    float Min { get; }
    float Max { get; }
    string Address { get; set; }
    event EventHandler<float[]>? ValueChanged;
}
