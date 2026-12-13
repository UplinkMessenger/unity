// WebGL: the same client over the TypeScript SDK (@uplinkmessenger/uplink-sdk), through Plugins/WebGL/uplink.jslib.
// The page must load the SDK as window.UplinkSDK first (the "WebGL template" sample does). The browser plays the call's
// sound itself (SpaceCall), so on WebGL there is no PCM for the engine: speakers are silent, and voices aren't placed.

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Uplink.Native
{
    internal sealed class WebGLBackend : IUplinkBackend
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern int UplinkJS_Available();
        [DllImport("__Internal")] private static extern string UplinkJS_LastError();
        [DllImport("__Internal")] private static extern string UplinkJS_GenerateKey();
        [DllImport("__Internal")] private static extern string UplinkJS_IdOf(string secret);
        [DllImport("__Internal")] private static extern int UplinkJS_ClientNew(string secret, string device);
        [DllImport("__Internal")] private static extern void UplinkJS_ClientFree(int client);
        [DllImport("__Internal")] private static extern string UplinkJS_ClientId(int client);
        [DllImport("__Internal")] private static extern int UplinkJS_Connect(int client, string url);
        [DllImport("__Internal")] private static extern int UplinkJS_Connected(int client);
        [DllImport("__Internal")] private static extern string UplinkJS_Poll(int client);
        [DllImport("__Internal")] private static extern int UplinkJS_SpaceCreate(int client, string title, int kind, string name);
        [DllImport("__Internal")] private static extern int UplinkJS_SpaceJoin(int client, string link, string name);
        [DllImport("__Internal")] private static extern int UplinkJS_SpaceLeave(int client, int space);
        [DllImport("__Internal")] private static extern string UplinkJS_SpaceLink(int client, int space);
        [DllImport("__Internal")] private static extern int UplinkJS_SetName(int client, int space, string name);
        [DllImport("__Internal")] private static extern int UplinkJS_Send(int client, int space, string text, string replyTo);
        [DllImport("__Internal")] private static extern int UplinkJS_Edit(int client, int space, string id, string text);
        [DllImport("__Internal")] private static extern int UplinkJS_Delete(int client, int space, string id);
        [DllImport("__Internal")] private static extern int UplinkJS_Typing(int client, int space, int on);
        [DllImport("__Internal")] private static extern int UplinkJS_MayReview(int client, int space);
        [DllImport("__Internal")] private static extern int UplinkJS_Approve(int client, int space, string id);
        [DllImport("__Internal")] private static extern string UplinkJS_Members(int client, int space);
        [DllImport("__Internal")] private static extern int UplinkJS_Block(int client, string id, int on);
        [DllImport("__Internal")] private static extern int UplinkJS_MuteMember(int client, int space, string id, int on);
        [DllImport("__Internal")] private static extern int UplinkJS_MuteForEveryone(int client, int space, string id, int on);
        [DllImport("__Internal")] private static extern int UplinkJS_Ban(int client, int space, string id, int on);
        [DllImport("__Internal")] private static extern int UplinkJS_CallJoin(int client, int space, int muted);
        [DllImport("__Internal")] private static extern int UplinkJS_CallLeave(int client, int space);
        [DllImport("__Internal")] private static extern int UplinkJS_SetMuted(int client, int space, int muted);
        [DllImport("__Internal")] private static extern int UplinkJS_SetPushToTalk(int client, int space, int on);
        [DllImport("__Internal")] private static extern int UplinkJS_SetTalkKey(int client, int space, int down);
        [DllImport("__Internal")] private static extern int UplinkJS_Talking(int client, int space, string id);
#else
        // Outside a WebGL player these are never reached: UplinkClient picks the native backend there.
        private static int UplinkJS_Available() => 0;
        private static string UplinkJS_LastError() => "WebGL only";
        private static string UplinkJS_GenerateKey() => throw new PlatformNotSupportedException();
        private static string UplinkJS_IdOf(string secret) => throw new PlatformNotSupportedException();
        private static int UplinkJS_ClientNew(string secret, string device) => 0;
        private static void UplinkJS_ClientFree(int client) { }
        private static string UplinkJS_ClientId(int client) => "";
        private static int UplinkJS_Connect(int client, string url) => 6;
        private static int UplinkJS_Connected(int client) => 0;
        private static string UplinkJS_Poll(int client) => "";
        private static int UplinkJS_SpaceCreate(int client, string title, int kind, string name) => 0;
        private static int UplinkJS_SpaceJoin(int client, string link, string name) => 0;
        private static int UplinkJS_SpaceLeave(int client, int space) => 6;
        private static string UplinkJS_SpaceLink(int client, int space) => "";
        private static int UplinkJS_SetName(int client, int space, string name) => 6;
        private static int UplinkJS_Send(int client, int space, string text, string replyTo) => 6;
        private static int UplinkJS_Edit(int client, int space, string id, string text) => 6;
        private static int UplinkJS_Delete(int client, int space, string id) => 6;
        private static int UplinkJS_Typing(int client, int space, int on) => 6;
        private static int UplinkJS_MayReview(int client, int space) => 0;
        private static int UplinkJS_Approve(int client, int space, string id) => 6;
        private static string UplinkJS_Members(int client, int space) => "";
        private static int UplinkJS_Block(int client, string id, int on) => 6;
        private static int UplinkJS_MuteMember(int client, int space, string id, int on) => 6;
        private static int UplinkJS_MuteForEveryone(int client, int space, string id, int on) => 6;
        private static int UplinkJS_Ban(int client, int space, string id, int on) => 6;
        private static int UplinkJS_CallJoin(int client, int space, int muted) => 6;
        private static int UplinkJS_CallLeave(int client, int space) => 6;
        private static int UplinkJS_SetMuted(int client, int space, int muted) => 6;
        private static int UplinkJS_SetPushToTalk(int client, int space, int on) => 6;
        private static int UplinkJS_SetTalkKey(int client, int space, int down) => 6;
        private static int UplinkJS_Talking(int client, int space, string id) => 0;
#endif

        // As the jslib writes them: field for field uplink_event. Filled by JsonUtility, so never assigned here.
#pragma warning disable 0649
        [Serializable]
        private class JsEvent
        {
            public int type;
            public int flags;
            public int space;
            public string memberId;
            public string name;
            public string messageId;
            public string text;
            public string replyTo;
            public string link;
            public long at;
            public long editedAt;
            public int code;
            public int automodAction;
            public int automodSeverity;
            public string automodCategory;
            public string automodMatched;
        }

        [Serializable]
        private class JsMember
        {
            public string id;
            public string name;
            public string role;
            public int flags;
            public bool inCall;
            public bool blocked;
        }

        [Serializable]
        private class JsMembers
        {
            public JsMember[] items;
        }

#pragma warning restore 0649

        private int _client;
        private readonly string _id;

        public WebGLBackend(string secretHex, string device)
        {
            if (UplinkJS_Available() == 0)
                throw new UplinkException(UplinkResult.Unsupported, "window.UplinkSDK isn't loaded: use the Uplink WebGL template");
            _client = UplinkJS_ClientNew(secretHex, device);
            if (_client == 0) throw new UplinkException(UplinkResult.Argument, UplinkJS_LastError());
            _id = UplinkJS_ClientId(_client);
        }

        public static string GenerateKey() => UplinkJS_GenerateKey();
        public static string IdOf(string secretHex) => UplinkJS_IdOf(secretHex);

        public string Id => _id;
        public bool Connected => _client != 0 && UplinkJS_Connected(_client) != 0;
        public string LastError => UplinkJS_LastError() ?? "";
        public bool EngineAudio => false;

        public int Connect(string url) => UplinkJS_Connect(_client, url);

        public bool Poll(UplinkEvent e)
        {
            if (_client == 0) return false;
            string json = UplinkJS_Poll(_client);
            if (string.IsNullOrEmpty(json)) return false;
            var j = JsonUtility.FromJson<JsEvent>(json);
            e.Type = (UplinkEventType)j.type;
            e.Flags = (UplinkFlags)j.flags;
            e.Space = (ulong)j.space;
            e.MemberId = j.memberId ?? "";
            e.Name = j.name ?? "";
            e.MessageId = j.messageId ?? "";
            e.Text = j.text ?? "";
            e.ReplyTo = j.replyTo ?? "";
            e.Link = j.link ?? "";
            e.At = j.at;
            e.EditedAt = j.editedAt;
            e.Code = j.code;
            e.AutomodAction = (UplinkAutomodAction)j.automodAction;
            e.AutomodSeverity = j.automodSeverity;
            e.AutomodCategory = j.automodCategory ?? "";
            e.AutomodMatched = j.automodMatched ?? "";
            return true;
        }

        private static int Handle(int h, out ulong space)
        {
            space = (ulong)Math.Max(h, 0);
            return h > 0 ? 0 : -h;
        }

        // The jslib answers a space's handle, or minus an uplink_result.
        public int SpaceCreate(string title, UplinkSpaceKind kind, string name, out ulong space) =>
            Handle(UplinkJS_SpaceCreate(_client, title, (int)kind, name), out space);

        public int SpaceJoin(string link, string name, out ulong space) =>
            Handle(UplinkJS_SpaceJoin(_client, link, name), out space);

        public int SpaceLeave(ulong space) => UplinkJS_SpaceLeave(_client, (int)space);

        public int SpaceLink(ulong space, out string link)
        {
            link = UplinkJS_SpaceLink(_client, (int)space) ?? "";
            return link.Length > 0 ? 0 : (int)UplinkResult.State;
        }

        public int SetName(ulong space, string name) => UplinkJS_SetName(_client, (int)space, name);
        public int Send(ulong space, string text, string replyTo) => UplinkJS_Send(_client, (int)space, text, replyTo ?? "");
        public int Edit(ulong space, string messageId, string text) => UplinkJS_Edit(_client, (int)space, messageId, text);
        public int Delete(ulong space, string messageId) => UplinkJS_Delete(_client, (int)space, messageId);
        public int Typing(ulong space, bool on) => UplinkJS_Typing(_client, (int)space, on ? 1 : 0);
        public bool MayReview(ulong space) => UplinkJS_MayReview(_client, (int)space) != 0;
        public int Approve(ulong space, string messageId) => UplinkJS_Approve(_client, (int)space, messageId);

        public void Members(ulong space, List<UplinkMember> into)
        {
            into.Clear();
            string json = UplinkJS_Members(_client, (int)space);
            if (string.IsNullOrEmpty(json)) return;
            var list = JsonUtility.FromJson<JsMembers>(json);
            if (list?.items == null) return;
            foreach (var m in list.items)
                into.Add(new UplinkMember
                {
                    Id = m.id ?? "",
                    Name = m.name ?? "",
                    Role = m.role ?? "",
                    Flags = (UplinkFlags)m.flags,
                    InCall = m.inCall,
                    Blocked = m.blocked,
                });
        }

        public int Block(string memberId, bool on) => UplinkJS_Block(_client, memberId, on ? 1 : 0);
        public int MuteMember(ulong space, string memberId, bool on) => UplinkJS_MuteMember(_client, (int)space, memberId, on ? 1 : 0);
        public int MuteForEveryone(ulong space, string memberId, bool on) => UplinkJS_MuteForEveryone(_client, (int)space, memberId, on ? 1 : 0);
        public int Ban(ulong space, string memberId, bool on) => UplinkJS_Ban(_client, (int)space, memberId, on ? 1 : 0);

        public int CallJoin(ulong space, bool muted) => UplinkJS_CallJoin(_client, (int)space, muted ? 1 : 0);
        public int CallLeave(ulong space) => UplinkJS_CallLeave(_client, (int)space);
        public int SetMuted(ulong space, bool muted) => UplinkJS_SetMuted(_client, (int)space, muted ? 1 : 0);
        public int SetPushToTalk(ulong space, bool on) => UplinkJS_SetPushToTalk(_client, (int)space, on ? 1 : 0);
        public int SetTalkKey(ulong space, bool down) => UplinkJS_SetTalkKey(_client, (int)space, down ? 1 : 0);
        public bool Talking(ulong space, string memberId) => UplinkJS_Talking(_client, (int)space, memberId) != 0;
        public int SetLoopback(ulong space, bool on) => (int)UplinkResult.Unsupported;

        // The browser takes the microphone and plays everyone itself.
        public int PushMicrophone(ulong space, float[] samples, int frames, int rate) => 0;

        public int PullSpeaker(ulong space, byte[] memberIdUtf8, float[] into, int frames, int rate)
        {
            Array.Clear(into, 0, frames);
            return 0;
        }

        public float SpeakerLevel(ulong space, byte[] memberIdUtf8) => 0f;

        public void Dispose()
        {
            if (_client == 0) return;
            UplinkJS_ClientFree(_client);
            _client = 0;
        }
    }
}
