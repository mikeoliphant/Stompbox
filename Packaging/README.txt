Stompbox

Copyright (c) 2024-2026 Mike Oliphant

Source code and license information can be found here:

https://github.com/mikeoliphant/Stompbox

Stompbox is licensed under the GPLv3 (LICENSE.md). The licenses folder has the licenses of the other software in this
package.

This package has Stompbox as an application, as a remote, and as a plugin for DAWs (Digital Audio Workstations):

- Stompbox: the application. Run StompboxHost (StompboxHost.exe on Windows) in that folder.
- StompboxRemote: the interface on its own, controlling a Stompbox running elsewhere (such as stompbox-jack on a
  Raspberry Pi) over the network. Run StompboxRemote (StompboxRemote.exe on Windows) in that folder.
- clap and vst3: the plugin, in CLAP and VST3 formats. For your DAW to see it, copy the StompboxPlugin folder to your
  CLAP folder, or StompboxPlugin.vst3 to your VST3 folder:
  - Windows: "C:\Program Files\Common Files\CLAP" and "C:\Program Files\Common Files\VST3"
  - Linux: ~/.clap and ~/.vst3
- stompbox-jack (Linux only): Stompbox without an interface, as a JACK client. See the Stompbox page above.

On Linux, you may have to make the programs executable first: chmod u+x StompboxHost

If you have an older version of the plugin in your VST3 folder, remove it first: both have the same plugin ID, so your
DAW would see the plugin twice.

The plugin needs .NET 10 installed (the .NET Desktop Runtime on Windows, the .NET Runtime on Linux):

https://dotnet.microsoft.com/en-us/download/dotnet/10.0

Your files (NAM models, impulse responses, presets) go in the "stompbox" folder in %APPDATA% on Windows, or in
~/.config on Linux. It is made the first time Stompbox runs.

If you are still having trouble getting the plugin to work, please check out troubleshooting instructions here:

https://github.com/mikeoliphant/Stompbox/blob/master/StompboxUI/StompboxPlugin/Troubleshooting.md
