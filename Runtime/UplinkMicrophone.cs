using UnityEngine;

namespace Uplink
{
    /// <summary>
    /// The player's microphone, from Unity's Microphone, handed to the call this client is in. Starts when a call is
    /// joined (CallJoined) and stops when it is left. Push-to-talk: set <see cref="pushToTalk"/>, and either name a
    /// <see cref="talkKey"/> (the legacy Input Manager) or set <see cref="TalkKeyDown"/> from your own input.
    ///
    /// On WebGL the browser takes the microphone itself (the TypeScript SDK's SpaceCall): this does nothing there.
    /// </summary>
    [AddComponentMenu("Uplink/Uplink Microphone")]
    public sealed class UplinkMicrophone : MonoBehaviour
    {
        [Tooltip("The client. Empty: UplinkClientBehaviour.Instance.")]
        public UplinkClientBehaviour client;

        [Tooltip("The microphone's name, as Microphone.devices lists it. Empty: the system's default.")]
        public string deviceName = "";

        public bool pushToTalk;

#if ENABLE_LEGACY_INPUT_MANAGER
        [Tooltip("Held to talk where push-to-talk is on (the legacy Input Manager). None: set TalkKeyDown yourself.")]
        public KeyCode talkKey = KeyCode.V;
#endif

        /// <summary>Held to talk, set by the game's own input, where push-to-talk is on.</summary>
        public bool TalkKeyDown { get; set; }

        private const int Rate = 48000;
        private UplinkClient _uplink;
        private ulong _space;
        private AudioClip _clip;
        private string _device;
        private int _read;
        private float[] _buf = new float[Rate];
        private bool _keyWas;
        private bool _pttWas;

        public bool Recording => _clip != null;
        public ulong Space => _space;

        private void Start()
        {
            var holder = client != null ? client : UplinkClientBehaviour.Instance;
            if (holder == null || holder.Client == null)
            {
                Debug.LogError("Uplink: a microphone needs an Uplink Client in the scene.");
                enabled = false;
                return;
            }
            _uplink = holder.Client;
            _uplink.EventReceived += OnEvent;
#if UNITY_IOS && !UNITY_EDITOR
            Application.RequestUserAuthorization(UserAuthorization.Microphone);
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
                UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
#endif
        }

        private void OnEvent(UplinkEvent e)
        {
            if (e.Type == UplinkEventType.CallJoined) Begin(e.Space);
            else if (e.Type == UplinkEventType.CallLeft && e.Space == _space) End();
            else if (e.Type == UplinkEventType.SpaceLeft && e.Space == _space) End();
        }

        /// <summary>Starts handing the microphone to <paramref name="space"/>'s call (done by itself on CallJoined).</summary>
        public void Begin(ulong space)
        {
            End();
            _space = space;
            _pttWas = !pushToTalk;
            Apply();
            if (!_uplink.EngineAudio) return;
#if !UNITY_WEBGL || UNITY_EDITOR
            _device = string.IsNullOrEmpty(deviceName) ? null : deviceName;
            // A second, looped: read as it fills.
            _clip = Microphone.Start(_device, true, 1, Rate);
            if (_clip == null)
            {
                Debug.LogError("Uplink: the microphone didn't start (none, or not allowed).");
                return;
            }
            _read = 0;
#endif
        }

        public void End()
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            if (_clip != null) Microphone.End(_device);
#endif
            _clip = null;
            _space = 0;
        }

        private void Apply()
        {
            if (_uplink == null || _space == 0) return;
            if (pushToTalk != _pttWas)
            {
                _pttWas = pushToTalk;
                _uplink.SetPushToTalk(_space, pushToTalk);
            }
            bool down = TalkKeyDown;
#if ENABLE_LEGACY_INPUT_MANAGER
            if (talkKey != KeyCode.None && Input.GetKey(talkKey)) down = true;
#endif
            if (down != _keyWas)
            {
                _keyWas = down;
                _uplink.SetTalkKey(_space, down);
            }
        }

        private void Update()
        {
            if (_uplink == null || _uplink.Disposed || _space == 0) return;
            Apply();
#if !UNITY_WEBGL || UNITY_EDITOR
            if (_clip == null) return;
            int at = Microphone.GetPosition(_device);
            if (at < 0 || at == _read) return;
            int length = _clip.samples;
            int count = at > _read ? at - _read : length - _read + at;
            if (count > _buf.Length) _buf = new float[count];
            if (at > _read)
            {
                _clip.GetData(_buf, _read);
            }
            else
            {
                // Round the end of the loop: the tail, then the start.
                var tail = new float[length - _read];
                _clip.GetData(tail, _read);
                System.Array.Copy(tail, _buf, tail.Length);
                if (at > 0)
                {
                    var head = new float[at];
                    _clip.GetData(head, 0);
                    System.Array.Copy(head, 0, _buf, tail.Length, at);
                }
            }
            _uplink.PushMicrophone(_space, _buf, count, _clip.frequency);
            _read = at;
#endif
        }

        private void OnDestroy()
        {
            End();
            if (_uplink != null) _uplink.EventReceived -= OnEvent;
        }
    }
}
