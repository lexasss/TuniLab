# TuniLab Demo "All-lab-Devices"

Developed to demonstrate the capabilities of TuniLab software in a single application, this demo app involves all devices in the TAUCHI's Driving lab.
The demo app can be used to test the integration of all devices and their functionalities.

After compiling the project, copy all files from the following project's assets folders into the corresponding Server's folders:
- [Images](Assets/Images/): to the `media` folder,
- [Sounds](Assets/Sounds/): to the `sounds` folder,

Run **TuniLab Server** first, then run the demo app.

## Demo app features

The following features are implemented in the demo app that can be set on/off at the start:

- `Belts & Brakes`: belt is tightened on sudden brakes.
- `Car Horn`: a horn sound is played when the middle button in the steering wheel top-right zone is pressed.
- `Car Turn Lights`: turn lights and sound are activated when the turn signal levers are pulled.
- `Speed Warnings`: the left mirror shows 
	- a warning sign when speed exceeds 15 m/s,
	- a critical sign when speed exceeds 19 m/s.
- `Sirene`: a sound is played by pressing a StreamDeck button
	- blue: around the room, 
	- pink: around the seat.
- `Hand Gesturing Zone`: a sound is played when the hand remains in the gesturing zone for more than 1 second.
- `Long Gaze-Offs`: a sound is played when the gaze is directed to the central console for longer than 2.5 seconds.

Note that for `Belts & Brakes` demo work the best, a user has to run **Sim Racing Studio** software first and make the initial calibration there.
Also, it is advised to run the **Simucube Tuner** app before starting the demo app.