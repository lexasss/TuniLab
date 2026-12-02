# TuniLab Server

The tool initiates the following [gRPC services](../Core/README.md):

- [Web-cameras](Camera/README.md)
- [CARLA simulator](Carla/README.md)
- [Simucube steering wheel and active pedals + MECA (passive) pedals](Driving/README.md)
- [Leap Motion hand tracker](LeapMotion/README.md)
- [MyGaze eye tracker](MyGaze/README.md)
- [Joysticks and gamepads](Pointing/README.md)
- [Screens](Screen/README.md)
- [SmartEye eye tracker](SmartEye/README.md)
- [Sound devices](SoundPlayer/README.md)
- [Stream Deck devices](StreamDeck/README.md)
- [TensionR belts](TensionR/README.md)
- [Tobii EyeX eye tracker](TobiiEyeX/README.md)

The server is designed to work with a **single** client app at a time.
However, it is not necessary to restart the server when a client app is restarted or replaced with another client app.

Note that each service provides `bool IsAvailable()` method that does not tell whether corresponding device(s) is available but rather whether a client may use other methods and all required software is installed and all other required services are running.