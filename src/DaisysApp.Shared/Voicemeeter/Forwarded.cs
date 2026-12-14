using System.Runtime.CompilerServices;

// (since 4.31.1b) the Voicemeeter Remote API is Core's, for the Status overlay: a module built before still finds it
[assembly: TypeForwardedTo(typeof(DaisysApp.Shared.Voicemeeter.VoicemeeterRemote))]
[assembly: TypeForwardedTo(typeof(DaisysApp.Shared.Voicemeeter.VoicemeeterKind))]
