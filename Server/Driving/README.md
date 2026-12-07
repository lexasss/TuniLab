# Driving service

This service is defined in [driving.proto](../../Core/protos/driving.proto) and exposes steering wheel and pedal-related driving telemetry and haptics.

## What it does

The service reports whether the Simucube base, wheel, and pedals are connected; exposes available periodic pedal effects; sets or plays pedal effects;
logs and streams driving data; and reports driving events such as connection or completed effect notifications.

## gRPC functions

- `bool IsAvailable()`
- `bool IsStreamingData()`
- `bool IsLogging()`
- `ConnectionStatus GetConnectionStatus()`
- `PeriodicEffectParameters GetPeriodicEffectParameters()`
- `bool SetPeriodicEffectParameters(PeriodicEffectParameters)`
- `bool PlayPedalEffect(PedalEffect)`
- `void StopPedalEffect(StopEffect)`
- `bool SetLogFileName(string)`
- `void Start()`
- `void Stop()`
- `stream Data ReadData()`
- `stream Event ReadEvents()`

## Main message types

- `ConnectionStatus` — connection state of the base, wheel, active pedals, and pedal hub.
- `PeriodicEffectParameters` — periodic effect type and frequency.
- `PedalEffect` — pedal, effect type, variable, amplitude, and duration.
- `StopEffect` — pedal to stop effect on.
- `Data` — steering wheel and pedal state, button states, and rotary/tilt inputs.
- `Event` — connection and effect completion events.
