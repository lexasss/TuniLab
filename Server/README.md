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

## X-Modal data streaming service

The server creates a connection to [X-Modal data streaming service](https://codeberg.org/roberto-fusco/xmodal-system/) (if available) and publishes data to it using [XModalApi](../XModalAPI/README.md).
The connection client is static, meaning that all channels must be declared in *X-Modal's* `designer/input_catalog.json`. 

A custom version of X-Modal system adapted for this project is available [here](https://homepages.tuni.fi/oleg.spakov/shared/x-modal-system-for-tunilab.zip). 
Unzip and launch `run.ps1`. The app designer is running on [localhost:8000](http://localhost:8000).
X-Modal system requires Python 3.12 or higher.

If the original X-Modal system is used, the static channels must be declared in `designer/input_catalog.json` files.
TuniLab inputs can be copied into the input catalog from `tunilab_xmodal_inputs.json`

