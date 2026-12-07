# Tuni Lab

The software uniting all devices in the Driving lab in Tampere University into a single service. 
The software can

- stream data over a network connection using gRPC protocol
- saves raw data to a log file
- fire relevant events 
- execute gRPC requests

## Supported devices

- Leap Motion hand tracker
- Tobii EyeX gaze tracker
- VI myGaze gaze tracker
- Tension R Belts
- CARLA emulator (telemetry)
- Simucube active pedals 
- Simucube Tahko steering wheel
- MECA passive pedals (brake and throttle)
- StreamDeck keyboard
- Web-cameras
- Joysticks and gamepads
- Screens (as visual media presentation devices)
- Sound devices

## Projects

- [Core](./Core/README.md): Definitions of gRPC services
- [Server](./Server/README.md): gRPC server
- [gRPC Clients](./GrpcClients/README.md): clients of gRPC services ready to be used in custom apps
- [Dashboard](./Dashboard/README.md): An example of an application that uses gRPC clients. Also serves for testing functionality of each service
- Demo:
	- [All-Lab-Devices](./Demo/AllLabDevices/README.md): Demo app that involves all devices available in the Driving lab
