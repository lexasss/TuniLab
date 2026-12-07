# Carla service

This service is defined in [carla.proto](../../Core/protos/carla.proto) and exposes Carla simulator telemetry and event streaming.

## What it does

The service checks whether the Carla integration is available, whether telemetry streaming is active, whether logging is enabled, and manages the telemetry field set. It can read simulator data, read event notifications, and start or stop telemetry streaming and logging.

## gRPC functions

- `bool IsAvailable()`
- `bool IsStreamingData()`
- `bool IsLogging()`
- `bool SetLogFileName(string)`
- `string[] GetTelemetryFields()`
- `bool SetStreamFields(strings[])`
- `string[] GetStreamFields()`
- `void Start()`
- `void Stop()`
- `stream Data ReadData()`
- `stream Event ReadEvents()`

## Main message types

- `Data` — map of telemetry field names to float values.
- `Event` — stream event notifications such as connection state.
