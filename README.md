<img width="400" alt="Image" src="https://github.com/user-attachments/assets/4e4ae15e-2f02-4046-99bd-34736ca5a4b1" />

Stompbox is a guitar amplification and effects application, arranged as a digital version of a guitar pedalboard.

It can be run as a plugin (VST3/CLAP on Windows/Linux) or as a standalone app on Windows (ASIO/JACK) or Linux (JACK/ALSA).
It can also be run as a headless [JACK Audio](https://github.com/jackaudio) client with a remote-controlled user interface. 

I run it as both a plugin in a DAW on my PC, and (mostly) headless on my Raspberry Pi pedalboard.

This is what the DAW-style interface looks like:

<img width="1213" height="659" alt="Stompbox" src="https://github.com/user-attachments/assets/210ccb9f-a21a-47b5-8717-7de77fa31be1" />

# Features

* Headless operation with a separate UI app that can be run remotely or locally
* MIDI support for switching presets, toggling effects
* [Neural Amp Modeler](https://github.com/sdatkinson/neural-amp-modeler) model support via [NeuralAudio](https://github.com/mikeoliphant/NeuralAudio).
* Cabinet impulse responses
* Tonestack/EQ
* Noise Gate
* Drive (clean boost, tube screamer)
* Fuzz
* Time-based effects
  - Delay  
  - Reverb (algorithmic and convolution)
  - Compressor
  - Chorus
  - Phaser
  - Flanger
  - Tremolo
  - Vibrato
  - Wah/Auto-Wah
* Tuner
* Audio file player

# Installing

Download from [the releases section of this repo](https://github.com/mikeoliphant/Stompbox/releases/latest):

- **Windows:** the installer (`Stompbox-<version>-setup.exe`) installs the standalone application, the remote and, optionally, the plugin (CLAP and VST3). Or use the zip.
- **Linux:** the tarball (`Stompbox-<version>-linux-x64.tar.gz`) has the standalone application, the remote, the plugin and stompbox-jack.
- **Raspberry Pi:** `stompbox-jack-<version>-rpi4.tar.gz` or `-rpi5` has stompbox-jack.
- **Android:** `Stompbox-<version>-android.tar.gz` has the remote, with the mobile interface, as an APK. Copy the APK to your phone and open it there to install it (you may have to allow installing apps from your browser or file manager). If you have a version from before 0.3.0 installed, uninstall it: the new one installs as a separate app.

The packages' README.txt says where everything goes. The plugin needs the [.NET 10 runtime](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) (the Desktop Runtime on Windows).

# User data location

When running locally (DAW plugin or standalone), files, such as NAM models, impulse responses, etc. go in your local user app folder ("%APPDATA%\stompbox" on Windows, "~/.config/stompbox" on Linux).
This folder will be created once you have run Stompbox at least once.

The "stompbox" folder has the following sub-folders:

**Presets** - folder to store configuration presets

**NAM** - folder containing .nam amp models

**Cabinets** - folder containing .wav format cabinet impulse responses

**Reverb** - folder containing .wav format convolution reverb files

**Music** - folder containing .wav audio files for the built-in audio looper

# Remote

The desktop remote app looks just like the plugin. There is also a mobile interface:

<img width="480" height="854" alt="stompbox-mobile" src="https://github.com/user-attachments/assets/3aed47a5-85a9-4ee2-86b4-a943d44030a7" />

Here is a video of it running on my pedalboard:

[![Neural Amp Modeler on Raspberry Pi](https://img.youtube.com/vi/2I_bxxzQs2s/0.jpg)](https://www.youtube.com/watch?v=2I_bxxzQs2s)

This is the hardware I'm using:
- Raspberry Pi 4
- Hotone Jogg audio interface
- Hotone Ampero Control MIDI Controller
- Wio Terminal (used for a display using my [SerialTFT](https://github.com/mikeoliphant/SerialTFT) app)

# Building

First clone the repository:
```bash
git clone --recurse-submodules -j4 https://github.com/mikeoliphant/Stompbox
cd Stompbox
```

Stompbox consists of both native C++ code, and C# code. The C++ code is the core audio engine. It can be run on its own, but it has no user interface.
The C# side provides the user interface - either directly, or remotely.

## Building the C++ code

On Windows:

```bash
cd build
cmake.exe -G "Visual Studio 18 2026" -A x64 ..
cmake --build . --config=release -j4
```

Note - you'll have to change the Visual Studio version if you are using a different one.

On Linux:

```bash
sudo apt-get install libjack-jackd2-dev
```

Build with:

```bash
cd build
cmake .. -DCMAKE_BUILD_TYPE="Release"
make
```

## Building the C# code

The C# code lives in the StompboxUI folder.

You can open the StompboxUI solution in Visual Studio or Visual Studio Code and build it there.

You can quickly build and run the standalone host by doing:

```bash
dotnet run -c Release --project ./StompboxHost
```

or the remote app with:

```bash
dotnet run -c Release --project ./StompboxRemote
```


or build everything with:

```bash
dotnet build -c Release
```

The plugin is built to **StompboxPlugin/bin/Release/net10.0/clap/StompboxPlugin** and **vst3/StompboxPlugin.vst3**, and **StompboxHost** runs it as a stand-alone application.

## Building the remote app on Linux

From the StompboxUI subfolder:

```
dotnet build -c Release StompboxRemote/StompboxRemote.csproj
```

and your executable will be: ```StompboxRemote/bin/Release/net10.0/StompboxRemote```

# Running headless with stompbox-jack

After building, the binary will be in build/stompbox-jack.

You must have [jack](https://github.com/jackaudio) installed and configured to run on your audio device. If jack is running (as the same user you run stompbox with), the running instance will be used, otherwise jack will be started using your default configuration.

stompbox-jack takes a single optional command-line argument - the name of the preset to start with.

Currently it will connect to the first available jack audio input, and the first two available jack audio outputs. It will also connect to any available jack midi inputs.

User data folders, ("Presets", "NAM", etc.) will be in the same folder you run stombox-jack from.


## MIDI Support

If you have MIDI enabled in jack, MIDI devices can be used to control stompbox behavior.

Via the remote user interface, you can configure ("..." -> "MIDI CC Map" in the UI) any MIDI CC to control whether an effect is enabled, or to control any effect parameter.

In addition, if you send a MIDI patch change event, stompbox will attempt to load a preset starting with the patch number (ie: MIDI patch change to 2 would load "02MyCoolPreset").

Some more complicated MIDI stomp-based UI is also available if you are running the serial display interface - it gives interactive access to patch changes, tuner, stomps, etc.

# Using a microcontroller display

Stompbox has built-in support for talking to a USB-connected microcontroller with display. I'm using a [Wio Terminal](https://www.seeedstudio.com/Wio-Terminal-p-4509.html), but any Arduino-compatible microcontroller with an SPI display should work. It requires installing my [SerialTFT](https://github.com/mikeoliphant/SerialTFT) Arduino sketch on the microcontroller.

# Web interface

[alscos](https://github.com/alscos) has created a web-based interface for controlling Stompbox. It can be found here: [https://github.com/alscos/Namnesis](https://github.com/alscos/Namnesis).
