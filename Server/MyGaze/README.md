# MyGaze service

This service is represented by the gaze tracking definition in [gaze.proto](../../Core/protos/gaze.proto) and is used for eye-tracking data acquisition from MyGaze devices.

## What it does

The service reports whether the eye tracker is available, connected, calibrating, calibrated, or tracking.
It supports gaze-data logging, reading gaze samples, and exposes event notifications about tracker status.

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

- `Status` — connection, calibration, and tracking state.
- `Sample` — timestamp and eye/camera coordinates for left, right, and combined gaze data.
- `Event` — status updates from the eye tracker.
