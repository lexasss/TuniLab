using AllLabDevices.Controllers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace AllLabDevices;

interface IDemoCase<out T> where T : IController
{
    string Name { get; }
    string Prompt { get; }
    bool IsEnabled { get; set; }
    T? Controller { get; }
    Type[] RequiredGrpcClients => T.RequiredGrpcClients;
    string[] RequiredMediaFiles => T.RequiredMediaFiles;
    string[] RequiredSoundFiles => T.RequiredSoundFiles;
    void Run(IHost host);
}

class DemoCase<T>(string name, string prompt,
        Action<T>? extraAction = null)
    : IDemoCase<T>
    where T : IController
{
    public string Name { get; } = name;
    public string Prompt { get; } = prompt;
    public bool IsEnabled { get; set; } = false;
    public T? Controller { get; private set; }

    public void Run(IHost host)
    {
        Controller = host.Services.GetRequiredService<T>();
        _extraAction?.Invoke(Controller);
    }

    readonly Action<T>? _extraAction = extraAction;
}
