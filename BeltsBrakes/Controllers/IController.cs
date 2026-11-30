namespace BeltsBrakes;

internal interface IController : IDisposable
{
    static virtual Type[] RequiredGrpcClients { get; } = [];
}
