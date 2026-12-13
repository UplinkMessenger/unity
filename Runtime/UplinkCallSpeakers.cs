using System;
using System.Collections.Generic;
using UnityEngine;

namespace Uplink
{
    /// <summary>
    /// Makes an <see cref="UplinkVoiceSpeaker"/> for everyone who comes into a call, and takes it away when they go.
    /// Each speaker is put under the Transform <see cref="PlaceSpeaker"/> answers for the player (their avatar, say), or
    /// under this GameObject where it answers null. Loopback's speaker is this client's own id.
    /// </summary>
    [AddComponentMenu("Uplink/Uplink Call Speakers")]
    public sealed class UplinkCallSpeakers : MonoBehaviour
    {
        [Tooltip("The client. Empty: UplinkClientBehaviour.Instance.")]
        public UplinkClientBehaviour client;

        [Tooltip("Copied for every speaker, where given: an AudioSource set up as the game wants it (rolloff, mixer group, spatializer).")]
        public AudioSource template;

        /// <summary>Where a player's voice comes from: (space, member id) to their Transform, or null for here.</summary>
        public Func<ulong, string, Transform> PlaceSpeaker;

        private readonly Dictionary<(ulong, string), UplinkVoiceSpeaker> _speakers = new Dictionary<(ulong, string), UplinkVoiceSpeaker>();
        private UplinkClient _uplink;

        public IReadOnlyDictionary<(ulong, string), UplinkVoiceSpeaker> Speakers => _speakers;

        private void Start()
        {
            var holder = client != null ? client : UplinkClientBehaviour.Instance;
            if (holder == null || holder.Client == null)
            {
                enabled = false;
                return;
            }
            client = holder;
            _uplink = holder.Client;
            _uplink.EventReceived += OnEvent;
        }

        private void OnEvent(UplinkEvent e)
        {
            switch (e.Type)
            {
                case UplinkEventType.CallMemberJoined:
                    Add(e.Space, e.MemberId);
                    break;
                case UplinkEventType.CallMemberLeft:
                    Remove(e.Space, e.MemberId);
                    break;
                case UplinkEventType.CallLeft:
                case UplinkEventType.SpaceLeft:
                    foreach (var key in new List<(ulong, string)>(_speakers.Keys))
                        if (key.Item1 == e.Space) Remove(key.Item1, key.Item2);
                    break;
            }
        }

        /// <summary>A speaker for (space, member), made where it isn't yet.</summary>
        public UplinkVoiceSpeaker Add(ulong space, string memberId)
        {
            if (_speakers.TryGetValue((space, memberId), out var had) && had != null) return had;
            var parent = PlaceSpeaker?.Invoke(space, memberId) ?? transform;
            var go = new GameObject($"Uplink voice {memberId.Substring(0, Math.Min(8, memberId.Length))}");
            go.transform.SetParent(parent, false);
            var source = go.AddComponent<AudioSource>();
            if (template != null)
            {
                source.outputAudioMixerGroup = template.outputAudioMixerGroup;
                source.rolloffMode = template.rolloffMode;
                source.minDistance = template.minDistance;
                source.maxDistance = template.maxDistance;
                source.spread = template.spread;
                source.dopplerLevel = template.dopplerLevel;
                source.spatialize = template.spatialize;
                source.volume = template.volume;
            }
            var speaker = go.AddComponent<UplinkVoiceSpeaker>();
            speaker.client = client;
            if (template != null) speaker.spatialBlend = template.spatialBlend;
            speaker.Bind(space, memberId);
            _speakers[(space, memberId)] = speaker;
            return speaker;
        }

        public void Remove(ulong space, string memberId)
        {
            if (!_speakers.TryGetValue((space, memberId), out var s)) return;
            _speakers.Remove((space, memberId));
            if (s != null) Destroy(s.gameObject);
        }

        private void OnDestroy()
        {
            if (_uplink != null) _uplink.EventReceived -= OnEvent;
        }
    }
}
