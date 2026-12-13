using UnityEngine;

namespace Uplink
{
    /// <summary>
    /// One player's voice, on an AudioSource: put it on the player's GameObject so Unity places the voice where they
    /// stand (the AudioSource's Spatial Blend, rolloff and spatializer apply as to any sound). The sound comes from a
    /// streamed AudioClip whose reader pulls the player's PCM from the library on the audio thread.
    ///
    /// On WebGL the browser plays the call itself, so this is silent there.
    /// </summary>
    [AddComponentMenu("Uplink/Uplink Voice Speaker")]
    [RequireComponent(typeof(AudioSource))]
    public sealed class UplinkVoiceSpeaker : MonoBehaviour
    {
        [Tooltip("The client. Empty: UplinkClientBehaviour.Instance.")]
        public UplinkClientBehaviour client;

        [Tooltip("1: placed in 3D where this GameObject is. 0: heard flat, as in a menu.")]
        [Range(0f, 1f)] public float spatialBlend = 1f;

        private AudioSource _source;
        private AudioClip _clip;
        // Read on the audio thread: set together, on the main thread, before the clip plays.
        private volatile UplinkClient _uplink;
        private ulong _space;
        private byte[] _id;
        private int _rate;

        public ulong Space => _space;
        public string MemberId { get; private set; } = "";

        /// <summary>How loud they were lately, 0 to 1, for a meter.</summary>
        public float Level => _uplink != null && _id != null ? _uplink.SpeakerLevel(_space, _id) : 0f;

        /// <summary>Whether they are talking now.</summary>
        public bool Talking => _uplink != null && _uplink.IsTalking(_space, MemberId);

        /// <summary>Plays <paramref name="memberId"/>'s voice in <paramref name="space"/>'s call from here.</summary>
        public void Bind(ulong space, string memberId)
        {
            var holder = client != null ? client : UplinkClientBehaviour.Instance;
            if (holder == null || holder.Client == null)
            {
                Debug.LogError("Uplink: a speaker needs an Uplink Client in the scene.");
                return;
            }
            Unbind();
            _space = space;
            MemberId = memberId;
            _id = UplinkClient.AudioId(memberId);
            _uplink = holder.Client;
            if (!_uplink.EngineAudio) return;
            _source = GetComponent<AudioSource>();
            _rate = AudioSettings.outputSampleRate;
            // A second's streamed clip, looped: Unity asks the reader for what to play next as it goes.
            _clip = AudioClip.Create($"Uplink voice {memberId}", _rate, 1, _rate, true, Read);
            _source.clip = _clip;
            _source.loop = true;
            _source.spatialBlend = spatialBlend;
            _source.playOnAwake = false;
            _source.Play();
        }

        public void Unbind()
        {
            _uplink = null;
            if (_source != null)
            {
                _source.Stop();
                _source.clip = null;
            }
            if (_clip != null)
            {
                Destroy(_clip);
                _clip = null;
            }
        }

        // The audio thread (or wherever Unity reads a streamed clip from).
        private void Read(float[] data)
        {
            var u = _uplink;
            if (u == null || _id == null)
            {
                System.Array.Clear(data, 0, data.Length);
                return;
            }
            u.PullSpeaker(_space, _id, data, data.Length, _rate);
        }

        private void OnValidate()
        {
            if (_source != null) _source.spatialBlend = spatialBlend;
        }

        private void OnDestroy() => Unbind();
    }
}
