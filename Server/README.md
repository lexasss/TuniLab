# TuniLab Server

TuniLab Server is a gRPC and WebSocket server that provides access to various devices and simulators found in the Tampere University Driving laboratory.
It is designed to run on Windows 10 or higher.

The server is designed to serve for a **single** client app at a time.
However, it is not necessary to restart the server when a client app is restarted or replaced with another client app.

TuniLab Server must be launched before launching any client app that uses it. 
To avoid hanging server instances, the client app must be closed before shutting down the server.

## gRPC services

The tool initiates the several [gRPC services](../Core/README.md) of three categories listed below.

Each service provides `bool IsAvailable()` method that indicates whether a client may use other methods, 
all required software is installed and all other required services are running. This method
does not tell whether corresponding device(s) is available.

All services also open an event stream.

### Device-controlling services

- [Web-cameras](Camera/README.md)
- [TensionR belts](TensionR/README.md)

### Device-controlling services with ability to upload files

- [Screens](Screen/README.md)
- [Sound player](SoundPlayer/README.md)
- [Stream Deck device](StreamDeck/README.md)

All these services implement the following gRPC methods:

- `Common.UploadResult UploadFile(Common.UploadRequest)`: uploads a file to the server. The file is stored in a separate folder for each service.
- `string[] GetFileList()`: returns a list of files available for the service.

### Data-producing services

- [MyGaze eye tracker](MyGaze/README.md)
- [Tobii EyeX eye tracker](TobiiEyeX/README.md)
- [SmartEye eye tracker](SmartEye/README.md)
- [Simucube steering wheel and active pedals + MECA (passive) pedals](Driving/README.md)
- [Leap Motion hand tracker](LeapMotion/README.md)
- [Joysticks and gamepads](Pointing/README.md)
- [CARLA simulator](Carla/README.md)

All these services implement the following gRPC methods:

- `void Start()`: starts data streaming from the device or simulator to the client app.
- `void Stop()`: stops data streaming.
- `bool SetLogFileName(string)`: sets the name of the log file for the service. All logs are stored in the server's `data` folder.

## X-Modal data streaming service

The server creates a connection to [X-Modal data streaming service](https://codeberg.org/roberto-fusco/xmodal-system/) (if available) and publishes data to it using [XModalApi](../XModalAPI/README.md).
The connection client can be either static (`XModalApi.StaticClient`) meaning that all channels must be declared in *X-Modal's* `designer/input_catalog.json`,
or dynamic (`XModalApi.LiveInput`) meaning that channels are created on-the-fly when the server starts and are removed when the server stops.
Static channels can be found in X-Modal system designer's **Input catalog** page as "Tuni-Lab".
Dynamic channels appear in the same page as "X-Modal Inputs".

A custom version of X-Modal system adapted for this project is available [here](https://homepages.tuni.fi/oleg.spakov/shared/x-modal-system-for-tunilab.zip). 
It requires Python 3.12 or higher. Unzip and launch `run.ps1`, then open the X-Modal system designer web-page on [localhost:8000](http://localhost:8000).

If the original X-Modal system is used, the static input channels must be declared in `designer/input_catalog.json`.
TuniLab inputs can be copied into the input catalog from `tunilab_xmodal_inputs.json`

## Usage

To support fast developemnt of TuniLab Server clients in C#, clients for most of the services were implmented in the [GrpcClients](../GrpcClients/README.md) library.
[Dashboard](../Dashboard/README.md) project demostrates how to use TuniLab Server and the gRPC clients in a WPF application (see the corresponding view-models). 
Another example can be found in [Demos/AllLabDevices](../Demos/AllLabDevices/README.md) project that demonstrates 
the usage of all devices present in the Tampere University Driving laboratory.