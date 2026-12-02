# Screen service

This service is defined in `root/Core/protos/screen.proto` and manages display screens and media playback.

## What it does

The service lists available screens, uploads media files to the server, retrieves the file list, shows or closes media on a selected screen, reports the currently visible media, and emits screen events such as hidden media IDs.

## gRPC functions

- `bool IsAvailable()`
- `Screens GetScreens()`
- `Common.UploadResult UploadFile(stream Common.UploadRequest)`
- `string[] GetFileList(google.protobuf.Empty)`
- `sring Show(Media)`
- `void Close(string)`
- `Medias GetVisibleMedias()`
- `stream Event ReadEvents()`

## Main message types

- `Screen` — screen ID, name, origin, and size.
- `Screens` — list of screens.
- `Media` — screen ID, file name, location, optional size, and optional duration.
- `Medias` — list of media.
- `Event` — hidden media event notifications.
