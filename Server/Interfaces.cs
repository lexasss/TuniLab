using Google.Protobuf.WellKnownTypes;
using Grpc.Core;

namespace Server;

internal interface IService : IDisposable
{
    public bool IsAvailable();
    public Task<Common.Bool> IsAvailable(
        Empty request,
        ServerCallContext context);
}

internal interface ITelemetryService : IService
{
    public XModalApi.ISource[] XModalSources { get; }

    public Task<Empty> Start(
        Empty request,
        ServerCallContext context);
    public Task<Empty> Stop(
        Empty request,
        ServerCallContext context);
    public Task<Common.Bool> SetLogFileName(
        Common.String request,
        ServerCallContext context);
}

internal interface IFileService : IService
{
    protected string StorageFolder { get; }

    public Task<Common.UploadResult> UploadFile(
        IAsyncStreamReader<Common.UploadRequest> requestStream,
        ServerCallContext context);
    public Task<Common.Strings> GetFileList(
            Empty request,
            ServerCallContext context);
}
