# Uplink for Unity

In-game text and voice chat over [Uplink](https://satellite.im): messages and calls sealed end to end, through Uplink's
relays, with the space's automod and roles. A player in the game and a person in the Uplink app can be in the same space.

**Untested.** Written before any Unity was run on it: [TESTING.md](TESTING.md) is what to try first. Voice's sound is
stubbed in the native library for now (see below).

## Install

Unity 2021.3 or later. Package Manager › **+** › **Add package from git URL…**:

```
https://github.com/UplinkMessenger/uplink-unity.git
```

(or **Add package from disk…** and pick this folder's `package.json`). The native library goes in `Plugins/`:

| Platform | File |
|---|---|
| Windows x64 | `Plugins/Windows/x86_64/uplink.dll` |
| macOS | `Plugins/macOS/libuplink.dylib` |
| Linux x64 | `Plugins/Linux/x86_64/libuplink.so` |
| iOS | `Plugins/iOS/libuplink.a` (called through `__Internal`) |
| Android arm64 | `Plugins/Android/arm64-v8a/libuplink.so` |
| WebGL | none: `Plugins/WebGL/uplink.jslib` over the TypeScript SDK (the *WebGL template* sample) |

Each is built from `ffi/` in [uplink-sdk](https://github.com/UplinkMessenger/uplink-sdk) (`cargo build -p uplink-ffi --release`).
The package's editor script sets each library's platforms from the folder it is in.

## Use

```csharp
using Uplink;
using UnityEngine;

public class Lobby : MonoBehaviour
{
    public UplinkClientBehaviour uplink;   // an "Uplink Client" component in the scene: it polls every Update
    ulong space;

    void Start()
    {
        var c = uplink.Client;
        c.Connected += () => space = c.JoinSpace(theLinkFromYourServer, "Player 1");
        c.MessageReceived += e => Debug.Log($"{e.Name}: {e.Text}");
        c.MessageHeld += e => Debug.Log($"held by the automod: {e.AutomodCategory}");
        c.SpaceJoined += (s, link) => c.JoinCall(s);
    }

    public void Say(string text) => uplink.Client.Send(space, text);
}
```

- **`UplinkClientBehaviour`** ("Uplink Client"): makes the client with the player's key (kept in PlayerPrefs, or set
  `Secret` yourself), connects, and calls `Poll` every Update. Every event is raised there, on the main thread.
- **`UplinkClient`**: spaces (`CreateSpace`, `JoinSpace`, `SpaceLink`), chat (`Send`, `Edit`, `Delete`, `SetTyping`,
  `Approve` for what the automod holds), members (`Members`, `MuteMember`, `Block`, `MuteForEveryone`, `Ban`), voice
  (`JoinCall`, `SetMuted`, `SetPushToTalk`, `SetTalkKey`, `IsTalking`).
- **`UplinkVoiceSpeaker`**: one player's voice on an `AudioSource`, so Unity places it where that GameObject is.
  **`UplinkCallSpeakers`** makes one for everyone who comes into the call, under the Transform you answer for them.
- **`UplinkMicrophone`**: Unity's `Microphone` into the call, with push-to-talk.

Samples (Package Manager › Uplink › Samples): **Chat and voice**, a scene with all of it; **WebGL template**, the page
that loads the TypeScript SDK for WebGL builds.

## What works and what is stubbed

The native library's chat, members, automod and call presence are real (uplink-core). Its **voice sound is stubbed**:
nothing is sent or heard from anyone else yet, as WebRTC and Opus are not in the Rust core. The microphone drives the
talking flag and push-to-talk, and **loopback** (`SetLoopback`) plays your own microphone back on a speaker under your
own id, so capture, playback and 3D placement can be tried. On WebGL the TypeScript SDK's `SpaceCall` is real voice,
played by the browser (not placed in 3D).

MIT.
