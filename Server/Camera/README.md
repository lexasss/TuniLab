# Camera service

This service is defined in `root/Core/protos/camera.proto` and provides access to a webcam or camera device and its recording pipeline.

## What it does

The service checks whether the camera and its stream are available, reports whether recording is active, sets or retrieves the video file name, lists available cameras and streams, and starts or stops video recording. It can also stream camera events such as recording state changes.

## gRPC functions

- `bool IsAvailable()`
- `bool IsCameraStreamReady()`
- `bool IsRecording()`
- `bool SetVideoFileName(string)`
- `string GetVideoFileName()`
- `Cameras GetCameras()`
- `bool SetCamera(Camera)`
- `Camera GetCurrentCamera()`
- `Streams GetStreams()`
- `bool SetStream(Stream)`
- `Stream GetCurrentStream()`
- `stream Event ReadEvents()`
- `bool Start()`
- `void Stop()`

## Main message types

- `Camera` — camera name and ID.
- `Cameras` — list of camera.
- `Stream` — index, width, height, and FPS.
- `Streams` — list of streams.
- `Event` — emitted events such as recording state changes.
