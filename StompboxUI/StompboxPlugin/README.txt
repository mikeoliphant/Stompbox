Stompbox

Copyright (c) 2024-2026 Mike Oliphant

Source code and license information can be found here:

https://github.com/mikeoliphant/StompboxUI

This is a VST3 and CLAP plugin, and as such must be run within a plugin host such as
a DAW (Digital Audio Workstation) application.

For your host to see the plugin, copy the "StompboxPlugin.vst3" folder (in "vst3")
to your VST3 path - usually "C:\Program Files\Common Files\VST3". Or, for a host
that supports CLAP, copy the "StompboxPlugin" folder (in "clap") to
"C:\Program Files\Common Files\CLAP".

If you have an older version of the plugin in your VST3 path, remove it first: both
have the same plugin ID, so your host would see the plugin twice.

**Important Note**: You must have the .NET 10.0 Desktop Runtime installed:

https://dotnet.microsoft.com/en-us/download/dotnet/10.0

If you are still having trouble getting the plugin to work, please check out
troubleshooting instructions here:

https://github.com/mikeoliphant/Stompbox/blob/master/StompboxUI/StompboxPlugin/Troubleshooting.md
