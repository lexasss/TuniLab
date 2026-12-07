# Pointing device service

This service is defined in [pointing.proto](../../Core/protos/pointing.proto) and provides access to pointing devices such as mice, joysticks, and gamepads.

## What it does

The service lists available devices of a given type, selects the monitored device, logs and streams pointing data, and emits device-connected events. 
It can also surface button, slider, and point-of-view input values from the current device.

## gRPC functions

- `bool IsAvailable()`
- `bool IsStreamingData()`
- `bool IsLogging()`
- `Devices GetDevices(DeviceRequest)`
- `bool SetDevice(Device)`
- `Device GetCurrentDevice()`
- `bool SetLogFileName(string)`
- `void Start()`
- `void Stop()`
- `stream Data ReadData()`
- `stream Event ReadEvents()`

## Main message types

- `DeviceRequest` — requested device type.
- `Device` — type and device name.
- `Devices` — list of devices.
- `Button`, `Slider`, `PointOfView` — input elements exposed by the device.
- `Data` — point position, buttons, sliders, point-of-view data, and optional rotation.
- `Event` — connection state notifications.
