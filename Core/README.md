# TuniLab Core

The library stores Protobuf definitions for the gRPC services.
It implements the most common functionality used on both sides, the server and clients.

The server is implemented in the [Server](../Server/README.md) library.
gRPC clients are implemented in the [GrpcClients](../GrpcClients/README.md) library.

## Protobuf services

The service definitions in the [protos](protos/) folder cover the interaction devices used in TAUCHI's Driving and other laboratories.

- `camera.proto` — Camera service for checking camera availability, stream readiness, recording state, setting or getting camera and video stream configuration, reading events, and starting or stopping video recording.
- `carla.proto` — Carla simulation service for checking availability, streaming telemetry, logging, setting telemetry fields, reading data and events, and starting or stopping the data stream.
- `driving.proto` — Driving service for monitoring Simucube connection status, periodic pedal effects, pedal effect playback, data streaming, logging, and reading driving events.
- `gaze.proto` — Gaze tracking service for checking availability, connection, calibration, and tracking state, logging gaze data, reading samples, and reading gaze events.
- `leap.proto` — Leap Motion service for checking availability and connection, configuring hand tracking, logging data, reading hand samples, and reading events.
- `pointing.proto` — Pointing device service for listing devices, setting the monitored device, logging data, streaming device data, and reading events.
- `screen.proto` — Screen service for listing available screens, uploading and retrieving media files, showing or closing visible media, and reading screen events.
- `se.proto` — SmartEye service for checking availability and connection, configuring the tracker, logging data, reading gaze vectors, and starting or stopping streaming.
- `server.proto` — Core server service for retrieving the Core version and build information.
- `sound.proto` — Sound player service for listing sound devices, uploading audio files, retrieving file lists, setting channel mapping, playing sounds, stopping playback, and reading playback events.
- `streamdeck.proto` — StreamDeck service for checking device connectivity, uploading button icons, listing icon files, reading keyboard properties, setting brightness and key states, and reading events.
- `tensionr.proto` — TensionR service for checking device connection and calibration state, connecting to a COM port, logging communication data, starting or stopping communication, calibrating the device, and setting tension.

These messages also include shared definitions in `common.proto` for common data types such as booleans, strings, vectors, points, upload requests, and repeated string lists.
