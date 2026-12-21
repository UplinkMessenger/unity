[![Uplink for Unity · View the latest CI results](https://raw.githubusercontent.com/UplinkMessenger/Uplink/project-status/unity.svg)](https://uplinkmessenger.com/tests/?repo=unity)

[![Unity CI](https://uplinkmessenger.com/ci-badges/unity.svg)](https://github.com/UplinkMessenger/unity/actions/workflows/ci.yml?query=branch%3Amain)

Bring a Uplink space into your Unity game so players can chat with friends in the app.

**[SDK docs](https://uplinkmessenger.com/docs/sdk/)  ·  [Unity setup](GUIDE.md)  ·  [Testing](TESTING.md)**

In Unity 2021.3+, open **Package Manager → + → Add package from git URL**.

```text
https://github.com/UplinkMessenger/unity.git
```

**Experimental** — Engine testing is pending. Native builds require a separate `uplink-ffi` library and support voice loopback only. See the [WebGL sample](Samples~/WebGLTemplate/) for browser audio.
