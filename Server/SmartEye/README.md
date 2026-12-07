# SmartEye service

This service is defined in [se.proto](../../Core/protos/se.proto) and provides integration with SmartEye tracking hardware.

## What it does

The service checks availability and connection state, configures the tracker using an IP and port, logs data, 
reads gaze data as vectors, and emits connection and intersection events.

## gRPC functions

- `bool IsAvailable()`
- `bool IsStreamingData()`
- `bool IsLogging()`
- `bool IsConnected()`
- `bool Connect(Configuration)`
- `bool SetLogFileName(string)`
- `void Start()`
- `void Stop()`
- `stream Vector ReadData()`
- `stream Event ReadEvents()`

## Main message types

- `Configuration` — IP, port, intersection source, filtering, and plane mapping mode.
- `Intersection` — named gaze intersection with a gaze point.
- `Intersections` — list of intersections.
- `Event` — connection and intersection notifications.
