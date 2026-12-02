# SoundPlayer service

This service is defined in `root/Core/protos/sound.proto` and plays audio from files or tones on supported sound devices.

## What it does

The service lists available sound devices, uploads audio files, retrieves stored audio files, allows per-channel gain mapping, plays sounds, stops playback, and provides playback-finished events.

## gRPC functions

- `bool IsAvailable()`
- `Devices GetDevices()`
- `Common.UploadResult UploadFile(stream Common.UploadRequest)`
- `string[] GetFileList()`
- `void SetChannelMap(ChannelMap)`
- `int Play(SoundDescription)`
- `void Stop(google.protobuf.Empty)`
- `stream Event ReadEvents()`

## Main message types

- `Device` — device ID, name, and channel count.
- `Devices` — list of sound devices.
- `ChannelMap` — per-channel gain mapping.
- `ToneDescription` — tone type, frequency, gain, duration, and channel enabling map.
- `FileDescription` — file name and channel enabling map.
- `SoundDescription` — either a file or a tone to play.
- `Event` — playback-finished notifications.
