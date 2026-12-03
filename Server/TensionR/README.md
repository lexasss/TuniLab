# TensionR service

This service is defined in `root/Core/protos/tensionr.proto` and controls a TensionR belt device.

## What it does

The service checks logging, connection, enablement, and calibration state; connects to a specified COM port; logs communication data; starts or stops device communication; calibrates the device; and sets belt tension on one or both sides.

## gRPC functions

- `bool IsAvailable()`
- `bool IsLogging()`
- `bool IsConnected()`
- `bool IsEnabled()`
- `bool IsCalibrated()`
- `bool Connect(string)`
- `bool SetLogFileName(string)`
- `ReadEvents() -> stream Event`
- `void Activate()`
- `void Deactivate()`
- `void Calibrate()`
- `void SetTension(Tension)`

## Main message types

- `Tension` — value and side (left, right, or both).
- `Event` — connection, calibration, and enablement events.
