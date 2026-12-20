# Testing on Windows

Nothing here has been run in Unity yet. The C# compiled against netstandard2.1 with .NET 8 and stand-in UnityEngine
types (2026-12-12), for the editor, WebGL, iOS and Android defines; the native library under it passed a two-client test
in C against a local relay on a Mac. This is the order to try it in, and what should happen at each step.

## 1. What to have

- **Unity 2021.3 LTS or later** (2022.3 LTS or Unity 6 are fine). The package says `"unity": "2021.3"`; it needs
  .NET Standard 2.1 (`Marshal.PtrToStringUTF8`).
- **Rust** from rustup.rs (the default `x86_64-pc-windows-msvc` toolchain), and the **Visual Studio Build Tools** with
  "Desktop development with C++" (the TLS code, `ring`, compiles C).
- **Git**, and both repos side by side: `uplink-sdk` (branch `game-engines`) and this one.
- Optional, for two players on one machine: **Dart** (for a local relay) and a second Unity editor or a built player.

## 2. Build the native library

```powershell
cd uplink-sdk
git checkout game-engines
cargo build -p uplink-ffi --release
```

That gives `target\release\uplink.dll`. If it fails on `ring` or `aws-lc`, the C++ build tools aren't found: open the
"x64 Native Tools Command Prompt for VS" and build from there.

A quick check outside Unity (from the same prompt), two clients on a local relay:

```powershell
cl ffi\examples\smoke.c /I ffi\include target\release\uplink.dll.lib /Fe:target\smoke.exe
copy target\release\uplink.dll target\
target\smoke.exe ws://127.0.0.1:8811/hub
```

It should end with `OK`. (A relay: from the Uplink app's `relay/`,
`dart run bin/relay.dart --port 8811 --data %TEMP%\relay` with `GHOST_HUB_NAMES=127.0.0.1:8811,127.0.0.1` and
`GHOST_USAGE=off` set. Or skip the relay and use `wss://satellite.im/hub` everywhere below.)

## 3. Put the library in the package and install it

1. Copy `uplink.dll` to `uplink-unity\Plugins\Windows\x86_64\uplink.dll`.
2. Make a new 3D project. Package Manager › **+** › **Add package from disk…** › `uplink-unity\package.json`.
   Install from disk first: the package is then editable, so Unity makes the `.meta` for the new DLL itself, and the
   package's `UplinkNativeImporter` sets it to Editor + Windows x64.
3. Check the DLL's import settings (select it under Packages › Uplink › Plugins): **Editor** and **Standalone Windows
   x86_64** ticked. If not, tick them and Apply.
4. Menu **Tools › Uplink › Check the native library**. It should say the library is found (ABI 1) with a new key's id.
   - "wasn't found": the DLL isn't where step 1 put it, or its settings exclude the editor. Unity loads a native DLL
     once per editor session: after replacing it, restart the editor.
   - `EntryPointNotFoundException`: the DLL is from another version of `ffi/`.

## 4. The sample

1. Package Manager › Uplink › Samples › **Chat and voice** › Import. Open
   `Assets/Samples/Uplink/0.1.0/Chat and voice/UplinkChatSample.unity`.
2. Play. Type the hub (`wss://satellite.im/hub`, or `ws://127.0.0.1:8811/hub`), **Connect**: "Connected as xxxxxxxx".
3. **Make a voice space**: the link shows. **Copy link**.
4. A second player: a built player of the same scene (File › Build And Run), or another project with the package,
   or the Uplink app (paste the link into the app). **Join by link** there.
5. Chat both ways: each message shows on both sides. Write a word on the automod's block list: on the sender's side it shows "(not sent) the
   automod blocked it". Something the automod holds (a milder word) shows `[held: …]` to the maker of the space with
   **Let through**.
6. Members: the other player is listed with their role. **Block** hides their messages; **Mute all** (as the maker)
   marks them silenced on both sides.
7. **Join the call** on both. Each side gets a cube for the other player. No sound comes from it: voice is stubbed
   (below). Tick **Hear myself (loopback)**: a cube appears to the right and your microphone plays from it, heard from the
   right in headphones. "You are talking" shows while you speak. With **Push to talk (hold V)**, it shows only while V is
   held.
8. Windows asks for the microphone the first time (Settings › Privacy › Microphone › desktop apps, if nothing is heard).

What to look at if something is off: the Console (every failure is logged or shown at the top of the sample), and
`UplinkClient.EventReceived` to log every event.

## 5. WebGL (later)

See `Samples~/WebGLTemplate/README.md`: the template, a bundled `uplink-sdk.js` beside it, served over HTTPS or
localhost. Its voice needs the TypeScript SDK's `SpaceCall` (branch `claude/voice` of uplink-sdk until merged).

## What is stubbed or unknown

- **Voice sound (stubbed in the native library):** nothing is sent to or heard from anyone else. Call presence is
  real: who is in the call, their names, mute flags and a moderator's mute. In the Uplink app a game player in the call
  shows as connecting, then stuck. Real sound needs WebRTC and Opus in the Rust core (`ffi/README.md` in uplink-sdk);
  the C# doesn't change for it.
- **Unknown: the streamed `AudioClip`** in `UplinkVoiceSpeaker`. Unity reads streamed clips ahead, so there may be a
  delay of a few hundred milliseconds, and the reader may be called before the speaker is bound. If the delay is bad, the
  other way is `OnAudioFilterRead` on the speaker's GameObject.
- **Unknown: the microphone's rate.** `Microphone.Start` asks for 48 kHz; the clip's own `frequency` is what is sent,
  and the library resamples.
- **Unknown: the hand-written scene** (`UplinkChatSample.unity`). If Unity won't open it, make an empty scene and add
  `UplinkChatSample` to an empty GameObject: it adds everything else, a camera and an AudioListener included.
- **Install from git:** the native libraries aren't committed yet. A release commits each with its `.meta` (Editor +
  its platform), since a git package is read-only and Unity won't make one.
- **Keys** are session-only by default. See the [player identity guide](README.md#player-identity) before testing upgrades.
- **Blocks** are kept only while the client is: set them again on start.
- Not built or tried: macOS, Linux, iOS, Android players, IL2CPP, and WebGL.

## Identity regression checks

Run `dotnet run --project "Tests~/Identity/Identity.csproj"` with .NET 8. This compiles the component against
small stand-ins for Unity and the native client. Repeat with the platform's real credential provider in a test player.

1. Start twice with no prior key. Check the ids differ and no key appears in PlayerPrefs.
2. Select two distinct player profiles. Sign out and check that each profile gets its own original id on restart.
3. Try an unavailable store, a corrupt entry and a failed save. The client must stay disconnected.
4. Seed a disposable old PlayerPrefs key. Check that migration preserves it on failure and removes it only after
   the protected copy is read back. Confirm a conflicting protected key remains intact.
