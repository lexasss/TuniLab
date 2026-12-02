namespace AllLabDevices.Controllers;

internal interface IController
{
    static virtual Type[] RequiredGrpcClients { get; } = [];
}
