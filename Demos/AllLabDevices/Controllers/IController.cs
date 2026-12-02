namespace AllLabDevices.Controllers;

internal interface IController
{
    static virtual Type[] RequiredGrpcClients { get; } = [];
    static virtual string[] RequiredMediaFiles { get; } = [];
    static virtual string[] RequiredSoundFiles { get; } = [];
}
