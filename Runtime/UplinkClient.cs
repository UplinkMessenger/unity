using System;
using System.Collections.Generic;
using Uplink.Native;

namespace Uplink
{
    /// <summary>
    /// One key on one hub: Uplink's chat and voice for a game. Plain C#: <see cref="UplinkClientBehaviour"/> holds one
    /// in a scene and polls it in Update. Call everything from the main thread, and <see cref="Poll"/> once a frame:
    /// events are raised from inside it, never from the library's threads.
    /// </summary>
    public sealed class UplinkClient : IDisposable
    {
        /// <summary>Uplink's own hub.</summary>
        public const string DefaultHub = "wss://satellite.im/hub";

        private readonly IUplinkBackend _b;
        private readonly UplinkEvent _event = new UplinkEvent();
        private bool _disposed;

        /// <summary>Every event, as it is polled. The same object is reused: copy what you keep.</summary>
        public event Action<UplinkEvent> EventReceived;
        public event Action Connected;
        /// <summary>The connection failed or closed: (why, the hub's close code). Every space was left with it.</summary>
        public event Action<string, int> Disconnected;
        /// <summary>A space is in: (space, its link).</summary>
        public event Action<ulong, string> SpaceJoined;
        /// <summary>A space couldn't be joined, or was left (put out, banned, the connection closed): (space, why).</summary>
        public event Action<ulong, string> SpaceLeft;
        public event Action<UplinkEvent> MessageReceived;
        public event Action<UplinkEvent> MessageEdited;
        public event Action<UplinkEvent> MessageDeleted;
        /// <summary>The automod held a message: only moderators see it, and may <see cref="Approve"/> it.</summary>
        public event Action<UplinkEvent> MessageHeld;
        /// <summary>A send failed; AutomodAction is Block where the automod blocked it.</summary>
        public event Action<UplinkEvent> SendFailed;
        public event Action<UplinkEvent> MemberJoined;
        public event Action<UplinkEvent> MemberLeft;
        /// <summary>Someone came into a call: a speaker to place (<see cref="UplinkVoiceSpeaker"/>).</summary>
        public event Action<UplinkEvent> CallMemberJoined;
        public event Action<UplinkEvent> CallMemberLeft;
        /// <summary>(space, member, talking): this client's own id too.</summary>
        public event Action<ulong, string, bool> TalkingChanged;

        /// <summary>A new key's secret (64 hex digits): the player's identity. Keep it.</summary>
        public static string GenerateKey()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return WebGLBackend.GenerateKey();
#else
            return NativeBackend.GenerateKey();
#endif
        }

        /// <summary>The id (name on the hub) of a key.</summary>
        public static string IdOf(string secretHex)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return WebGLBackend.IdOf(secretHex);
#else
            return NativeBackend.IdOf(secretHex);
#endif
        }

        /// <summary>The native library's ABI version (uplink.h's UPLINK_ABI_VERSION): throws DllNotFoundException where it isn't found. 0 on WebGL.</summary>
        public static uint LibraryAbi()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return 0;
#else
            return UplinkNative.uplink_abi_version();
#endif
        }

        /// <summary>The ABI version this package was written for.</summary>
        public const uint PackageAbi = 1;

        /// <param name="secretHex">The player's key (<see cref="GenerateKey"/>).</param>
        /// <param name="device">This install's name on the hub, 64 characters at most: the game's name, say.</param>
        public UplinkClient(string secretHex, string device)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            _b = new WebGLBackend(secretHex, device);
#else
            _b = new NativeBackend(secretHex, device);
#endif
        }

        /// <summary>This client's id (32 hex digits).</summary>
        public string Id => _b.Id;
        public bool IsConnected => !_disposed && _b.Connected;
        /// <summary>Whether sound comes to the engine to place (false on WebGL, where the browser plays it).</summary>
        public bool EngineAudio => _b.EngineAudio;
        internal IUplinkBackend Backend => _b;
        internal bool Disposed => _disposed;

        private void Check(int r)
        {
            if (r != 0) throw new UplinkException((UplinkResult)r, _b.LastError);
        }

        public void Connect(string url = DefaultHub) => Check(_b.Connect(url));

        /// <summary>Hands over everything that happened since the last poll, raising the events. Main thread, once a frame.</summary>
        public void Poll()
        {
            if (_disposed) return;
            // At most so many a frame, so a flood of catching up doesn't stall one.
            for (int i = 0; i < 256 && _b.Poll(_event); i++) Raise(_event);
        }

        private void Raise(UplinkEvent e)
        {
            EventReceived?.Invoke(e);
            switch (e.Type)
            {
                case UplinkEventType.Connected: Connected?.Invoke(); break;
                case UplinkEventType.Disconnected: Disconnected?.Invoke(e.Text, e.Code); break;
                case UplinkEventType.SpaceJoined: SpaceJoined?.Invoke(e.Space, e.Link); break;
                case UplinkEventType.SpaceFailed:
                case UplinkEventType.SpaceLeft: SpaceLeft?.Invoke(e.Space, e.Text); break;
                case UplinkEventType.Message: MessageReceived?.Invoke(e); break;
                case UplinkEventType.Edited: MessageEdited?.Invoke(e); break;
                case UplinkEventType.Deleted: MessageDeleted?.Invoke(e); break;
                case UplinkEventType.Held: MessageHeld?.Invoke(e); break;
                case UplinkEventType.SendFailed: SendFailed?.Invoke(e); break;
                case UplinkEventType.MemberJoined: MemberJoined?.Invoke(e); break;
                case UplinkEventType.MemberLeft: MemberLeft?.Invoke(e); break;
                case UplinkEventType.CallMemberJoined: CallMemberJoined?.Invoke(e); break;
                case UplinkEventType.CallMemberLeft: CallMemberLeft?.Invoke(e); break;
                case UplinkEventType.Talking: TalkingChanged?.Invoke(e.Space, e.MemberId, e.Has(UplinkFlags.Talking)); break;
            }
        }

        // --- spaces and chat -----------------------------------------------------------------------------------------

        /// <summary>Makes a space owned by this key and joins it, writing as <paramref name="name"/>. SpaceJoined follows with its link.</summary>
        public ulong CreateSpace(string title, UplinkSpaceKind kind, string name)
        {
            Check(_b.SpaceCreate(title, kind, name, out ulong s));
            return s;
        }

        /// <summary>Joins a space by its link. SpaceJoined, or SpaceLeft with why, follows.</summary>
        public ulong JoinSpace(string link, string name)
        {
            Check(_b.SpaceJoin(link, name, out ulong s));
            return s;
        }

        public void LeaveSpace(ulong space) => Check(_b.SpaceLeave(space));

        public string SpaceLink(ulong space)
        {
            Check(_b.SpaceLink(space, out string link));
            return link;
        }

        public void SetName(ulong space, string name) => Check(_b.SetName(space, name));

        /// <summary>Sends a message; it comes back as MessageReceived (Mine), or SendFailed.</summary>
        public void Send(ulong space, string text, string replyTo = null) => Check(_b.Send(space, text, replyTo));

        /// <summary>Edits one of this client's own messages. Throws with Blocked where the automod would block the new words.</summary>
        public void Edit(ulong space, string messageId, string text) => Check(_b.Edit(space, messageId, text));

        public void Delete(ulong space, string messageId) => Check(_b.Delete(space, messageId));
        public void SetTyping(ulong space, bool on) => Check(_b.Typing(space, on));

        /// <summary>Whether this client may review what the automod holds.</summary>
        public bool MayReview(ulong space) => _b.MayReview(space);

        public void Approve(ulong space, string messageId) => Check(_b.Approve(space, messageId));

        // --- members -------------------------------------------------------------------------------------------------

        /// <summary>Who is in the space now (who said they are here, and who is in its call), into a list you keep.</summary>
        public void Members(ulong space, List<UplinkMember> into) => _b.Members(space, into);

        public List<UplinkMember> Members(ulong space)
        {
            var list = new List<UplinkMember>();
            _b.Members(space, list);
            return list;
        }

        /// <summary>Blocks someone for this client, in every space: their messages and sound. Not kept: set again after a restart.</summary>
        public void Block(string memberId, bool on = true) => Check(_b.Block(memberId, on));

        /// <summary>Mutes someone's sound for this client only.</summary>
        public void MuteMember(ulong space, string memberId, bool on = true) => Check(_b.MuteMember(space, memberId, on));

        /// <summary>Mutes someone for everyone in the space's call (owner and admins).</summary>
        public void MuteForEveryone(ulong space, string memberId, bool on = true) => Check(_b.MuteForEveryone(space, memberId, on));

        public void Ban(ulong space, string memberId, bool on = true) => Check(_b.Ban(space, memberId, on));

        // --- voice ---------------------------------------------------------------------------------------------------

        /// <summary>Comes into the space's call. CallJoined, or CallLeft with why, follows.</summary>
        public void JoinCall(ulong space, bool muted = false) => Check(_b.CallJoin(space, muted));

        public void LeaveCall(ulong space) => Check(_b.CallLeave(space));
        public void SetMuted(ulong space, bool muted) => Check(_b.SetMuted(space, muted));

        /// <summary>With push-to-talk on, the microphone goes only while <see cref="SetTalkKey"/> holds it down.</summary>
        public void SetPushToTalk(ulong space, bool on) => Check(_b.SetPushToTalk(space, on));

        public void SetTalkKey(ulong space, bool down) => Check(_b.SetTalkKey(space, down));
        public bool IsTalking(ulong space, string memberId) => _b.Talking(space, memberId);

        /// <summary>Testing: plays this client's own microphone back as a speaker under its own <see cref="Id"/>.</summary>
        public void SetLoopback(ulong space, bool on) => Check(_b.SetLoopback(space, on));

        /// <summary>The microphone's sound, mono, at <paramref name="rate"/> Hz. Any thread.</summary>
        public void PushMicrophone(ulong space, float[] samples, int frames, int rate)
        {
            if (!_disposed) _b.PushMicrophone(space, samples, frames, rate);
        }

        /// <summary>Someone's sound, mono, at <paramref name="rate"/> Hz; answers how many frames were real sound. Any thread.</summary>
        public int PullSpeaker(ulong space, byte[] memberIdUtf8, float[] into, int frames, int rate)
        {
            if (_disposed)
            {
                Array.Clear(into, 0, frames);
                return 0;
            }
            return _b.PullSpeaker(space, memberIdUtf8, into, frames, rate);
        }

        public float SpeakerLevel(ulong space, byte[] memberIdUtf8) => _disposed ? 0f : _b.SpeakerLevel(space, memberIdUtf8);

        /// <summary>A member id as the audio functions take it, made once.</summary>
        public static byte[] AudioId(string memberId)
        {
            var bytes = new byte[System.Text.Encoding.UTF8.GetByteCount(memberId) + 1];
            System.Text.Encoding.UTF8.GetBytes(memberId, 0, memberId.Length, bytes, 0);
            return bytes;
        }

        /// <summary>Leaves every space and call and closes the connection.</summary>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _b.Dispose();
        }
    }
}
