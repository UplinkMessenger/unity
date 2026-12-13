# Chat and voice sample

Open `UplinkChatSample.unity` and press Play (or put `UplinkChatSample` on an empty GameObject in any scene).

1. **Connect** to the hub typed (`wss://satellite.im/hub`, or `ws://127.0.0.1:8811/hub` for a relay on this machine).
2. **Make a voice space**, then **Copy link** and give it to a second player (another editor, a build, or the Uplink
   app); or paste a link and **Join by link**.
3. Chat. A message the automod holds shows `[held: why]`; a moderator (the space's maker) can **Let through**.
4. **Join the call**. Each player in it gets a cube round the camera with their voice on it. **Hear myself
   (loopback)** puts your own microphone on a cube to the right: the way to hear the voice path while the library's
   voice sound is stubbed (TESTING.md).
