# Uplink WebGL template

On WebGL the package runs over Uplink's TypeScript SDK in the page (Plugins/WebGL/uplink.jslib), not the native library.

1. Move `WebGLTemplates/` from this sample into your project's `Assets/` (Unity only finds templates in
   `Assets/WebGLTemplates/`), then pick **Uplink** in Player Settings › WebGL › Resolution and Presentation.
2. Bundle the SDK into one ES module beside `index.html`, from `UplinkMessenger/uplink-sdk`:

   ```sh
   cd js && npm install && npx esbuild src/index.ts --bundle --format=esm --outfile=<project>/Assets/WebGLTemplates/Uplink/uplink-sdk.js
   ```

   Calls need `SpaceCall`, in the SDK from its calls work on (branch `claude/voice` until it is merged).
3. Serve the build over HTTPS (or from localhost): browsers give the microphone only to secure pages.

The browser plays the call's sound itself, so on WebGL voices are not placed in 3D and `UplinkVoiceSpeaker` is silent.
