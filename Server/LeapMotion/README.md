# Leap Motion service

This service is defined in `root/Core/protos/leap.proto` and provides Leap Motion hand tracking functionality.

## What it does

The service checks whether the Leap Motion service is available and connected, configures hand tracking parameters, logs data, reads hand samples, and exposes connection and hand-state events.

## gRPC functions

- `bool IsAvailable()`
- `bool IsStreamingData()`
- `bool IsLogging()`
- `bool IsConnected()`
- `void Configure(Configuration)`
- `bool SetLogFileName(string)`
- `stream Sample ReadData()`
- `stream Event ReadEvents()`
- `void Start()`
- `void Stop()`

## Main message types

- `Configuration` — tracking configuration, including custom proximity box and transform settings.
- `Sample` — palm position and fingertip positions.
- `Event` — hand connection and visibility/close events.
