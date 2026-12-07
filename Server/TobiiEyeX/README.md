# Tobii EyeX service

This service is represented by the gaze tracking definition in [gaze.proto](../../Core/protos/gaze.proto) and provides eye-tracking functionality for Tobii EyeX hardware.

## What it does

The service reports whether the tracker is available, connected, calibrating, calibrated, or tracking. 
It supports gaze-data logging, reads gaze samples, and exposes status events for the live eye-tracking workflow.

## gRPC functions

- `bool IsAvailable()`
- `bool IsStreamingData()`
- `bool IsLogging()`
- `bool IsConnected()`
- `bool IsCalibrating()`
- `bool IsCalibrated()`
- `bool IsTracking()`
- `bool SetLogFileName(string)`
- `void Start()`
- `void Stop()`
- `stream Sample ReadData()`
- `stream Event ReadEvents()`

## Main message types

- `Status` — device connection and calibration status.
- `Sample` — timestamp and eye/camera position data.
- `Event` — eye tracker status events.
