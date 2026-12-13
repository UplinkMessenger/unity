#if !(UNITY_WEBGL && !UNITY_EDITOR)
// Not in a WebGL player: there the TypeScript SDK stands in (WebGL/WebGLBackend.cs).
using System;
using System.Collections.Generic;
using System.Text;
using static Uplink.Native.UplinkNative;

namespace Uplink.Native
{
    /// <summary>The native library, through P/Invoke.</summary>
    internal sealed class NativeBackend : IUplinkBackend
    {
        private IntPtr _client;
        private readonly string _id;
        // Held while the audio thread is inside the library, and while the client is freed: so a speaker never pulls
        // from a freed client.
        private readonly object _audio = new object();

        public NativeBackend(string secretHex, string device)
        {
            uint abi = uplink_abi_version();
            if (abi != AbiVersion)
                throw new UplinkException(UplinkResult.Unsupported, $"the native library is ABI {abi}; this package wants {AbiVersion}");
            int r = uplink_client_new(Utf8(secretHex), Utf8(device), out _client);
            if (r != 0) throw new UplinkException((UplinkResult)r, Str(uplink_last_error()));
            _id = Str(uplink_client_id(_client));
        }

        public static string GenerateKey()
        {
            var buf = new byte[65];
            int r = uplink_keys_generate(buf, (UIntPtr)buf.Length);
            if (r != 0) throw new UplinkException((UplinkResult)r, Str(uplink_last_error()));
            return Encoding.ASCII.GetString(buf, 0, 64);
        }

        public static string IdOf(string secretHex)
        {
            var buf = new byte[33];
            int r = uplink_keys_id(Utf8(secretHex), buf, (UIntPtr)buf.Length);
            if (r != 0) throw new UplinkException((UplinkResult)r, Str(uplink_last_error()));
            return Encoding.ASCII.GetString(buf, 0, 32);
        }

        public string Id => _id;
        public bool Connected => _client != IntPtr.Zero && uplink_connected(_client) != 0;
        public string LastError => Str(uplink_last_error());
        public bool EngineAudio => true;

        public int Connect(string url) => uplink_connect(_client, Utf8(url));

        public bool Poll(UplinkEvent e)
        {
            if (_client == IntPtr.Zero || uplink_poll(_client, out NativeEvent n) == 0) return false;
            e.Type = (UplinkEventType)n.type;
            e.Flags = (UplinkFlags)n.flags;
            e.Space = n.space;
            e.MemberId = Str(n.member_id);
            e.Name = Str(n.name);
            e.MessageId = Str(n.message_id);
            e.Text = Str(n.text);
            e.ReplyTo = Str(n.reply_to);
            e.Link = Str(n.link);
            e.At = (long)n.at;
            e.EditedAt = (long)n.edited_at;
            e.Code = n.code;
            e.AutomodAction = (UplinkAutomodAction)n.automod_action;
            e.AutomodSeverity = (int)n.automod_severity;
            e.AutomodCategory = Str(n.automod_category);
            e.AutomodMatched = Str(n.automod_matched);
            return true;
        }

        public int SpaceCreate(string title, UplinkSpaceKind kind, string name, out ulong space) =>
            uplink_space_create(_client, Utf8(title), (uint)kind, Utf8(name), out space);

        public int SpaceJoin(string link, string name, out ulong space) =>
            uplink_space_join(_client, Utf8(link), Utf8(name), out space);

        public int SpaceLeave(ulong space) => uplink_space_leave(_client, space);

        public int SpaceLink(ulong space, out string link)
        {
            link = "";
            int r = uplink_space_link(_client, space, null, UIntPtr.Zero, out UIntPtr needed);
            if (r != (int)UplinkResult.Buffer) return r;
            var buf = new byte[(int)needed];
            r = uplink_space_link(_client, space, buf, (UIntPtr)buf.Length, out needed);
            if (r == 0) link = Encoding.UTF8.GetString(buf, 0, buf.Length - 1);
            return r;
        }

        public int SetName(ulong space, string name) => uplink_set_name(_client, space, Utf8(name));
        public int Send(ulong space, string text, string replyTo) => uplink_send(_client, space, Utf8(text), Utf8(replyTo));
        public int Edit(ulong space, string messageId, string text) => uplink_edit(_client, space, Utf8(messageId), Utf8(text));
        public int Delete(ulong space, string messageId) => uplink_delete(_client, space, Utf8(messageId));
        public int Typing(ulong space, bool on) => uplink_typing(_client, space, on ? 1 : 0);
        public bool MayReview(ulong space) => uplink_may_review(_client, space) != 0;
        public int Approve(ulong space, string messageId) => uplink_approve(_client, space, Utf8(messageId));

        public void Members(ulong space, List<UplinkMember> into)
        {
            into.Clear();
            int n = (int)uplink_member_count(_client, space);
            for (int i = 0; i < n; i++)
            {
                if (uplink_member_at(_client, space, (UIntPtr)i, out NativeMember m) != 0) continue;
                into.Add(new UplinkMember
                {
                    Id = Str(m.id),
                    Name = Str(m.name),
                    Role = Str(m.role),
                    Flags = (UplinkFlags)m.flags,
                    InCall = m.in_call != 0,
                    Blocked = m.blocked != 0,
                });
            }
        }

        public int Block(string memberId, bool on) => uplink_block(_client, Utf8(memberId), on ? 1 : 0);
        public int MuteMember(ulong space, string memberId, bool on) => uplink_mute_member(_client, space, Utf8(memberId), on ? 1 : 0);
        public int MuteForEveryone(ulong space, string memberId, bool on) => uplink_mute_for_everyone(_client, space, Utf8(memberId), on ? 1 : 0);
        public int Ban(ulong space, string memberId, bool on) => uplink_ban(_client, space, Utf8(memberId), on ? 1 : 0);

        public int CallJoin(ulong space, bool muted) => uplink_call_join(_client, space, muted ? 1 : 0);
        public int CallLeave(ulong space) => uplink_call_leave(_client, space);
        public int SetMuted(ulong space, bool muted) => uplink_call_set_muted(_client, space, muted ? 1 : 0);
        public int SetPushToTalk(ulong space, bool on) => uplink_call_set_push_to_talk(_client, space, on ? 1 : 0);
        public int SetTalkKey(ulong space, bool down) => uplink_call_set_talk_key(_client, space, down ? 1 : 0);
        public bool Talking(ulong space, string memberId) => uplink_call_talking(_client, space, Utf8(memberId)) != 0;
        public int SetLoopback(ulong space, bool on) => uplink_call_set_loopback(_client, space, on ? 1 : 0);

        public int PushMicrophone(ulong space, float[] samples, int frames, int rate)
        {
            lock (_audio)
            {
                if (_client == IntPtr.Zero) return (int)UplinkResult.State;
                return uplink_call_push_microphone(_client, space, samples, (UIntPtr)frames, (uint)rate);
            }
        }

        public int PullSpeaker(ulong space, byte[] memberIdUtf8, float[] into, int frames, int rate)
        {
            lock (_audio)
            {
                if (_client == IntPtr.Zero)
                {
                    Array.Clear(into, 0, frames);
                    return 0;
                }
                return (int)uplink_call_pull_speaker(_client, space, memberIdUtf8, into, (UIntPtr)frames, (uint)rate);
            }
        }

        public float SpeakerLevel(ulong space, byte[] memberIdUtf8)
        {
            lock (_audio)
            {
                return _client == IntPtr.Zero ? 0f : uplink_call_speaker_level(_client, space, memberIdUtf8);
            }
        }

        public void Dispose()
        {
            lock (_audio)
            {
                if (_client == IntPtr.Zero) return;
                uplink_client_free(_client);
                _client = IntPtr.Zero;
            }
        }
    }
}
#endif
