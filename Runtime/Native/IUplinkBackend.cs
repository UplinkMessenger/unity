using System.Collections.Generic;

namespace Uplink.Native
{
    /// <summary>
    /// What <see cref="UplinkClient"/> stands on: the native library (every platform but WebGL), or the TypeScript SDK
    /// through uplink.jslib (WebGL). Results are uplink_result codes; <see cref="LastError"/> says more.
    /// </summary>
    internal interface IUplinkBackend
    {
        string Id { get; }
        bool Connected { get; }
        string LastError { get; }
        /// <summary>Whether this backend hands sound to the engine (the native one) or plays it itself (WebGL).</summary>
        bool EngineAudio { get; }

        int Connect(string url);
        bool Poll(UplinkEvent into);

        int SpaceCreate(string title, UplinkSpaceKind kind, string name, out ulong space);
        int SpaceJoin(string link, string name, out ulong space);
        int SpaceLeave(ulong space);
        int SpaceLink(ulong space, out string link);
        int SetName(ulong space, string name);

        int Send(ulong space, string text, string replyTo);
        int Edit(ulong space, string messageId, string text);
        int Delete(ulong space, string messageId);
        int Typing(ulong space, bool on);
        bool MayReview(ulong space);
        int Approve(ulong space, string messageId);

        void Members(ulong space, List<UplinkMember> into);
        int Block(string memberId, bool on);
        int MuteMember(ulong space, string memberId, bool on);
        int MuteForEveryone(ulong space, string memberId, bool on);
        int Ban(ulong space, string memberId, bool on);

        int CallJoin(ulong space, bool muted);
        int CallLeave(ulong space);
        int SetMuted(ulong space, bool muted);
        int SetPushToTalk(ulong space, bool on);
        int SetTalkKey(ulong space, bool down);
        bool Talking(ulong space, string memberId);
        int SetLoopback(ulong space, bool on);

        // Any thread (the audio thread): ids as UTF-8 with a NUL, made once by the caller.
        int PushMicrophone(ulong space, float[] samples, int frames, int rate);
        int PullSpeaker(ulong space, byte[] memberIdUtf8, float[] into, int frames, int rate);
        float SpeakerLevel(ulong space, byte[] memberIdUtf8);

        void Dispose();
    }
}
