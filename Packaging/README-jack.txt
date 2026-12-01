stompbox-jack

Copyright (c) 2024-2026 Mike Oliphant

Source code and license information can be found here:

https://github.com/mikeoliphant/Stompbox

Stompbox is licensed under the GPLv3 (LICENSE.md). The licenses folder has the licenses of the other software in this
package.

stompbox-jack is Stompbox without an interface, as a JACK client, for a Raspberry Pi pedalboard. Control it over the
network with StompboxRemote (in the Windows and Linux packages), connecting to the Pi's address (TCP port 24639).

You need JACK installed and configured for your audio device. If JACK is running (as the same user), stompbox-jack
uses it; otherwise it starts JACK with your default configuration.

Run it from the folder you want your files in (you may have to make it executable first: chmod u+x stompbox-jack):

  ./stompbox-jack [preset name]

The optional argument is the preset to start with. It connects to the first JACK audio input, the first two audio
outputs and any MIDI inputs.

Your files go in folders next to where it runs:

- Presets: presets (made the first time it runs)
- NAM: .nam amp models
- Cabinets: .wav cabinet impulse responses
- Reverb: .wav convolution reverb impulse responses
- Music: .wav files for the audio file player

For MIDI control and more, see the Stompbox page above.
