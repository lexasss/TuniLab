namespace BeltsBrakes.Controllers;

internal interface IController : IDisposable
{
    static virtual Type[] RequiredGrpcClients { get; } = [];
}
