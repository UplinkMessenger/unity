using System;

namespace Uplink
{
    /// <summary>What an <see cref="UplinkEvent"/> says happened (uplink.h, uplink_event_type).</summary>
    public enum UplinkEventType : uint
    {
        None = 0,
        Connected = 1,
        Disconnected = 2,
        SpaceJoined = 3,
        SpaceFailed = 4,
        SpaceLeft = 5,
        Message = 6,
        Edited = 7,
        Deleted = 8,
        Held = 9,
        Released = 10,
        SendFailed = 11,
        MemberJoined = 12,
        MemberLeft = 13,
        Typing = 14,
        Roster = 15,
        CallJoined = 16,
        CallLeft = 17,
        CallMemberJoined = 18,
        CallMemberLeft = 19,
        CallMember = 20,
        Talking = 21,
        CallMuted = 22,
    }

    [Flags]
    public enum UplinkFlags : uint
    {
        None = 0,
        /// <summary>This client wrote it.</summary>
        Mine = 1 << 0,
        /// <summary>Its writer signed it.</summary>
        Signed = 1 << 1,
        Edited = 1 << 2,
        /// <summary>The automod holds it: the others don't see it until a moderator lets it through.</summary>
        Held = 1 << 3,
        Banned = 1 << 4,
        Typing = 1 << 5,
        Talking = 1 << 6,
        /// <summary>They said they are muted (on <see cref="UplinkEventType.CallMuted"/>: this client is).</summary>
        Muted = 1 << 7,
        /// <summary>Muted for everyone by a moderator, or their role may not speak.</summary>
        Silenced = 1 << 8,
        Reply = 1 << 9,
    }

    public enum UplinkAutomodAction : uint
    {
        Allow = 0,
        Hold = 1,
        Block = 2,
    }

    public enum UplinkSpaceKind : uint
    {
        /// <summary>Chat and a call.</summary>
        Voice = 0,
        /// <summary>Chat only.</summary>
        Text = 1,
        /// <summary>A call you walk around in, with chat.</summary>
        Open = 2,
    }

    /// <summary>uplink_result.</summary>
    public enum UplinkResult
    {
        Ok = 0,
        Argument = 1,
        State = 2,
        NotAllowed = 3,
        Blocked = 4,
        Buffer = 5,
        Unsupported = 6,
        Internal = 7,
    }

    /// <summary>One thing that happened, handed over by <see cref="UplinkClient.Poll"/> on the main thread.</summary>
    public sealed class UplinkEvent
    {
        public UplinkEventType Type;
        public UplinkFlags Flags;
        /// <summary>The space it happened in; 0 for the client's own events.</summary>
        public ulong Space;
        /// <summary>Who: a message's writer, a member, a speaker.</summary>
        public string MemberId = "";
        public string Name = "";
        public string MessageId = "";
        /// <summary>A message's words, or what went wrong.</summary>
        public string Text = "";
        public string ReplyTo = "";
        /// <summary>On <see cref="UplinkEventType.SpaceJoined"/>: the space's link, to hand to others.</summary>
        public string Link = "";
        /// <summary>Milliseconds since 1970: when a message was written.</summary>
        public long At;
        public long EditedAt;
        /// <summary>On <see cref="UplinkEventType.Disconnected"/>: the hub's close code, or 0.</summary>
        public int Code;
        public UplinkAutomodAction AutomodAction;
        /// <summary>0 to 4.</summary>
        public int AutomodSeverity;
        /// <summary>The worst reason's: slur, hate, threat, selfharm, harassment, sexual, profanity, spam, custom.</summary>
        public string AutomodCategory = "";
        /// <summary>The word found, its middle letters hidden.</summary>
        public string AutomodMatched = "";

        public bool Has(UplinkFlags f) => (Flags & f) == f;
        public bool Mine => Has(UplinkFlags.Mine);
        public DateTimeOffset Time => DateTimeOffset.FromUnixTimeMilliseconds(At);

        public override string ToString() =>
            $"{Type} space={Space} who={MemberId} name={Name} text={Text} flags={Flags}";
    }

    /// <summary>Someone in a space, as of <see cref="UplinkClient.Members"/>.</summary>
    public struct UplinkMember
    {
        public string Id;
        public string Name;
        /// <summary>The roster's role id: owner, admin, moderator, member, listener…</summary>
        public string Role;
        /// <summary>Silenced (muted for everyone), Banned, Muted (by this client), Talking.</summary>
        public UplinkFlags Flags;
        public bool InCall;
        public bool Blocked;
    }

    public sealed class UplinkException : Exception
    {
        public readonly UplinkResult Result;

        public UplinkException(UplinkResult result, string message) : base($"{result}: {message}")
        {
            Result = result;
        }
    }
}
