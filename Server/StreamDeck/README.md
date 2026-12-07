# StreamDeck service

This service is defined in [streamdeck.proto](../../Core/protos/streamdeck.proto) and provides control over a StreamDeck device.

## What it does

The service checks whether the device is available, uploads button icon files, lists icon files, queries keyboard properties, 
adjusts brightness, sets the icon or color of a key, and emits key press and connection events.

## gRPC functions

- `bool IsAvailable()`
- `bool IsConnected()`
- `UploadResult UploadFile(stream UploadRequest)`
- `string[] GetFileList()`
- `Keyboard GetKeyboard()`
- `void SetBrightness(int)`
- `bool SetKey(Key)`
- `stream Event ReadEvents()`

## Main message types

- `Key` — key ID and file name or color.
- `KeyState` — key ID and pressed state.
- `Keyboard` — number of keys, rows, columns, size, and gap.
- `Event` — connection and key state events.
