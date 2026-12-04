namespace Server;

internal class Settings
{
    public XModalSettings XModal { get; set; } = new();
    public CarlaSettings Carla { get; set; } = new();
    public ScreenSettings Screen { get; set; } = new([]);
}

internal record class CarlaSettings(
    string Ip = "127.0.0.1",
    int Port = 20777,
    bool IsEmulating = false,
    bool IsVerbose = false
);

internal record KnowScreenSettings(
    string Name,
    string Monitor,
    int? OffsetX = null
);
internal record class ScreenSettings(
    KnowScreenSettings[] KnownScreens
);


internal enum XModalClientMode
{
    Static,
    Dynamic
}

internal record XModalSettings(
    XModalClientMode ClientMode = XModalClientMode.Static
);
