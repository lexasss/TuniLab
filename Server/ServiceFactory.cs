using Grpc.Core;
using Grpc.Reflection;
using Grpc.Reflection.V1Alpha;
using Microsoft.Extensions.DependencyInjection;
using ServiceDescriptor = Google.Protobuf.Reflection.ServiceDescriptor;

namespace Server;

record GrpcService(IService Service, Grpc.Core.Server Server, string? Name, int Port);

internal class ServiceFactory
{
    public static Task<GrpcService?>[] CreateFactories(
        ServiceProvider serviceProvider,
        ServiceTypes enabledServices)
    {
        List<Task<GrpcService?>> result = [
            CreateServiceFactory<ServerService>(
                serviceProvider,
                null,
                (int)Common.Ports.Server,
                GrpcServer.Dispatcher.Descriptor,
                service => GrpcServer.Dispatcher.BindService(
                    (GrpcServer.Dispatcher.DispatcherBase)service
                )
            )
        ];
        if (enabledServices.HasFlag(ServiceTypes.LeapMotion))
            result.Add(CreateServiceFactory<LeapMotion.LeapMotionService>(
                serviceProvider,
                "LeapMotion",
                (int)Common.Ports.LeapMotion,
                global::LeapMotion.Dispatcher.Descriptor,
                service => global::LeapMotion.Dispatcher.BindService(
                    (global::LeapMotion.Dispatcher.DispatcherBase)service
                )
            ));
        if (enabledServices.HasFlag(ServiceTypes.MyGaze))
            result.Add(CreateServiceFactory<MyGaze.MyGazeService>(
                serviceProvider,
                "MyGaze",
                (int)Common.Ports.MyGaze,
                Gaze.Dispatcher.Descriptor,
                service => Gaze.Dispatcher.BindService(
                    (Gaze.Dispatcher.DispatcherBase)service
                )
            ));
        if (enabledServices.HasFlag(ServiceTypes.TobiiEyeX))
            result.Add(CreateServiceFactory<TobiiEyeX.TobiiEyeXService>(
                serviceProvider,
                "Tobii EyeX",
                (int)Common.Ports.TobiiEyeX,
                Gaze.Dispatcher.Descriptor,
                service => Gaze.Dispatcher.BindService(
                    (Gaze.Dispatcher.DispatcherBase)service
                )
            ));
        if (enabledServices.HasFlag(ServiceTypes.SmartEye))
            result.Add(CreateServiceFactory<SmartEye.SmartEyeService>(
                serviceProvider,
                "Smart Eye",
                (int)Common.Ports.SmartEye,
                global::SmartEye.Dispatcher.Descriptor,
                service => global::SmartEye.Dispatcher.BindService(
                    (global::SmartEye.Dispatcher.DispatcherBase)service
                )
            ));
        if (enabledServices.HasFlag(ServiceTypes.Sound))
            result.Add(CreateServiceFactory<SoundPlayer.SoundPlayerService>(
                serviceProvider,
                "Sound Player",
                (int)Common.Ports.SoundPlayer,
                global::SoundPlayer.Dispatcher.Descriptor,
                service => global::SoundPlayer.Dispatcher.BindService(
                    (global::SoundPlayer.Dispatcher.DispatcherBase)service
                )
            ));
        if (enabledServices.HasFlag(ServiceTypes.Screen))
            result.Add(CreateServiceFactory<Screen.ScreenService>(
                serviceProvider,
                "Screen",
                (int)Common.Ports.Screen,
                global::Screen.Dispatcher.Descriptor,
                service => global::Screen.Dispatcher.BindService(
                    (global::Screen.Dispatcher.DispatcherBase)service
                )
            ));
        if (enabledServices.HasFlag(ServiceTypes.Gamepad))
            result.Add(CreateServiceFactory<Pointing.PointingService>(
                serviceProvider,
                "Pointing",
                (int)Common.Ports.Pointing,
                global::Pointing.Dispatcher.Descriptor,
                service => global::Pointing.Dispatcher.BindService(
                    (global::Pointing.Dispatcher.DispatcherBase)service
                )
            ));
        if (enabledServices.HasFlag(ServiceTypes.Belt))
            result.Add(CreateServiceFactory<TensionR.TensionRService>(
                serviceProvider,
                "TensionR Belt",
                (int)Common.Ports.TensionR,
                global::TensionR.Dispatcher.Descriptor,
                service => global::TensionR.Dispatcher.BindService(
                    (global::TensionR.Dispatcher.DispatcherBase)service
                )
            ));
        if (enabledServices.HasFlag(ServiceTypes.StreamDeck))
            result.Add(CreateServiceFactory<StreamDeck.StreamDeckService>(
                serviceProvider,
                "Stream Deck",
                (int)Common.Ports.StreamDeck,
                global::StreamDeck.Dispatcher.Descriptor,
                service => global::StreamDeck.Dispatcher.BindService(
                    (global::StreamDeck.Dispatcher.DispatcherBase)service
                )
            ));
        if (enabledServices.HasFlag(ServiceTypes.Driving))
            result.Add(CreateServiceFactory<Driving.DrivingService>(
                serviceProvider,
                "Driving",
                (int)Common.Ports.Driving,
                global::Driving.Dispatcher.Descriptor,
                service => global::Driving.Dispatcher.BindService(
                    (global::Driving.Dispatcher.DispatcherBase)service
                )
            ));
        if (enabledServices.HasFlag(ServiceTypes.Camera))
            result.Add(CreateServiceFactory<Camera.CameraService>(
                serviceProvider,
                "Camera",
                (int)Common.Ports.Camera,
                global::Camera.Dispatcher.Descriptor,
                service => global::Camera.Dispatcher.BindService(
                    (global::Camera.Dispatcher.DispatcherBase)service
                )
            ));
        if (enabledServices.HasFlag(ServiceTypes.CarlaTel))
            result.Add(CreateServiceFactory<CarlaTel.CarlaTelService>(
                serviceProvider,
                "CarlaTel",
                (int)Common.Ports.Carla,
                global::CarlaTel.Dispatcher.Descriptor,
                service => global::CarlaTel.Dispatcher.BindService(
                    (global::CarlaTel.Dispatcher.DispatcherBase)service
                )
            ));
        if (enabledServices.HasFlag(ServiceTypes.CarlaLib))
            result.Add(CreateServiceFactory<CarlaLib.CarlaLibService>(
                serviceProvider,
                "CarlaLib",
                (int)Common.Ports.CarlaLib,
                global::CarlaLib.Dispatcher.Descriptor,
                service => global::CarlaLib.Dispatcher.BindService(
                    (global::CarlaLib.Dispatcher.DispatcherBase)service
                )
            ));
        return result.ToArray();
    }

    #region Internal

    private static async Task<GrpcService?> CreateServiceFactory<T>(
        IServiceProvider serviceProvider,
        string? name,
        int port,
        ServiceDescriptor descriptor,
        Func<IService, ServerServiceDefinition> getBoundService)
            where T : IService
    {
        IService service = await Task.Run(() =>
            serviceProvider.GetRequiredService<T>()
        );

        if (service.IsAvailable())
        {
            var reflectionServiceImpl = new ReflectionServiceImpl(
                descriptor,
                ServerReflection.Descriptor
            );
            var server = new Grpc.Core.Server
            {
                Services = {
                    getBoundService(service),
                    ServerReflection.BindService(reflectionServiceImpl)
                },
                Ports = {
                    new ServerPort(
                        "0.0.0.0",
                        port,
                        ServerCredentials.Insecure
                    )
                }
            };
            server.Start();

            return new GrpcService(service, server, name, port);
        }
        else
        {
            service.Dispose();
        }

        return null;
    }

    #endregion
}
