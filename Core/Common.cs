using Google.Protobuf.WellKnownTypes;

namespace Common;

public static class Constants
{
    public const string CORE_VERSION = "0.6";
    public const int FILE_CHUNK_SIZE = 64 * 1024;

}

public enum Ports
{
    Server = 30049,
    LeapMotion = 30050,
    MyGaze = 30051,
    TobiiEyeX = 30052,
    SmartEye = 30053,
    SoundPlayer = 30054,
    Screen = 30055,
    Pointing = 30056,
    TensionR = 30057,
    StreamDeck = 30058,
    Driving = 30059,
    Camera = 30060,
    Carla = 30061,
    CarlaLib = 30062,
}

public interface ILoggable
{
    string[] ToStringArray();
    string[] ToStringArray(int decimals);
}

public static class Awaitable
{
    public static Task<Empty> Empty { get; } =
        Task.FromResult(new Empty());
    public static Task<Bool> True { get; } =
        Task.FromResult(Bool.True);
    public static Task<Bool> False { get; } =
        Task.FromResult(Bool.False);
    public static Task<Bool> From(bool value) =>
        Task.FromResult(new Bool()
        {
            Value = value
        });
    public static Task<Int> From(int value) =>
        Task.FromResult(new Int()
        {
            Value = value
        });
    public static Task<Double> From(double value) =>
        Task.FromResult(new Double()
        {
            Value = value
        });
    public static Task<String> EmptyString { get; } =
        Task.FromResult(String.Empty);
    public static Task<String> From(string value) =>
        Task.FromResult(new String()
        {
            Value = value
        });
    public static Task<Strings> From(IEnumerable<string> values)
    {
        var result = new Strings();
        result.Items.AddRange(values);
        return Task.FromResult(result);
    }
}

public partial class Bool
{
    public static Bool False { get; } = new Bool(false);
    public static Bool True { get; } = new Bool(true);
    public Bool(bool value)
    {
        Value = value;
    }
}

public partial class String
{
    public static String Empty { get; } = new String(string.Empty);
    public String(string value)
    {
        Value = value;
    }
}

public partial class Vector : ILoggable
{
    public readonly static Vector ZEROS = new()
    {
        X = 0,
        Y = 0,
        Z = 0
    };
    public readonly static Vector ONES = new()
    {
        X = 1,
        Y = 1,
        Z = 1
    };
    public static Vector Empty => new()
    {
        X = 0,
        Y = 0,
        Z = 0
    };
    public void Deconstruct(out double x, out double y, out double z)
    {
        x = X;
        y = Y;
        z = Z;
    }
    public string[] ToStringArray() => [
        X.ToString(),
        Y.ToString(),
        Z.ToString()
    ];
    public string[] ToStringArray(int decimals) => [
        X.ToString($"F{decimals}"),
        Y.ToString($"F{decimals}"),
        Z.ToString($"F{decimals}")
    ];
}

public partial class Point : ILoggable
{
    public readonly static Point ZEROS = new()
    {
        X = 0,
        Y = 0
    };
    public void Deconstruct(out double x, out double y)
    {
        x = X;
        y = Y;
    }
    public string[] ToStringArray() => [
        X.ToString(),
        Y.ToString()
    ];
    public string[] ToStringArray(int decimals) => [
        X.ToString($"F{decimals}"),
        Y.ToString($"F{decimals}")
    ];
}

public partial class Size : ILoggable
{
    public void Deconstruct(out double width, out double height)
    {
        width = Width;
        height = Height;
    }
    public string[] ToStringArray() => [
        Width.ToString(),
        Height.ToString()
    ];
    public string[] ToStringArray(int decimals) => [
        Width.ToString($"F{decimals}"),
        Height.ToString($"F{decimals}")
    ];
}