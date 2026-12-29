using GrpcClients;

namespace AllLabDevices;

internal class Communicator
{
    public IClient[] Clients { get; }

    public Communicator(IEnumerable<IClient> clients)
    {
        _carla = (CarlaTelClient)clients.First(client => client is CarlaTelClient);

        Clients = clients.ToArray();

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
                streammableClient.Stop();
            if (client is IClearable clearableClient)
                clearableClient.Clear();
        }
    }

    #region Internal

    readonly CarlaTelClient _carla;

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
