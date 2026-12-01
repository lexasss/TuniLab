using GrpcClients;

namespace BeltsBrakes;

internal class Communicator
{
    public IClient[] Clients { get; }

    public Communicator(
        CarlaClient carlaClient,
        TensionRClient tensionRClient,
        ScreenClient screenClient,
        DrivingClient drivingClient,
        SoundPlayerClient soundPlayerClient,
        StreamDeckClient streamDeckClient,
        LeapMotionClient leapMotionClient,
        SmartEyeClient smartEyeClient)
    {
        _carla = carlaClient;
        _tensionR = tensionRClient;
        _screen = screenClient;
        _driving = drivingClient;
        _soundPlayer = soundPlayerClient;
        _streamDeck = streamDeckClient;
        _leapMotion = leapMotionClient;
        _smartEye = smartEyeClient;

        Clients = [
            _carla,
            _tensionR,
            _screen,
            _driving,
            _soundPlayer,
            _streamDeck,
            _leapMotion,
            _smartEye,
        ];

        _requiredClients = Clients;    // by default, all clients are required
    }

    public bool CheckClientAvailablility(Type[] requiredClientTypes)
    {
        try
        {
            _requiredClients = Clients
                .Where(c => requiredClientTypes.Contains(c.GetType()))
                .ToArray();

            WaitUntilAllConditionsMet(() => _requiredClients.All(client => client.IsAvailable));
        }
        catch
        {
            return false;
        }

        return true;
    }

    public void Start()
    {
        _carla.SetStreamingFields(["speed", "gforce_longitudinal"]);

        foreach (var client in _requiredClients)
        {
            if (client is IStreammable streammableClient)
                streammableClient.Start();
        }
    }

    public void Stop()
    {
        foreach (var client in _requiredClients)
        {
            if (client is IStreammable streammableClient)
                streammableClient.Start();
            if (client is IClearable clearableClient)
                clearableClient.Clear();
        }
    }

    #region Internal

    readonly CarlaClient _carla;
    readonly TensionRClient _tensionR;
    readonly ScreenClient _screen;
    readonly DrivingClient _driving;
    readonly SoundPlayerClient _soundPlayer;
    readonly StreamDeckClient _streamDeck;
    readonly LeapMotionClient _leapMotion;
    readonly SmartEyeClient _smartEye;

    IClient[] _requiredClients;

    private static void WaitUntilAllConditionsMet(Func<bool> condition, int timeoutMs = 5000)
    {
        var startTime = DateTime.Now;
        while (!condition())
        {
            if ((DateTime.Now - startTime).TotalMilliseconds > timeoutMs)
                throw new TimeoutException($"Condition not met within {(double)timeoutMs/1000:F1} seconds.");
            Thread.Sleep(100);
        }
    }

    #endregion
}
