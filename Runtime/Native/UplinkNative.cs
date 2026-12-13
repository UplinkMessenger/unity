#if !(UNITY_WEBGL && !UNITY_EDITOR)
// Not in a WebGL player: there the TypeScript SDK stands in (WebGL/WebGLBackend.cs).
// The C interface (uplink.h in UplinkMessenger/uplink-sdk, ffi/include), as P/Invoke. Keep in step with the header:
// UplinkNative.AbiVersion must equal its UPLINK_ABI_VERSION.

using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Uplink.Native
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct NativeEvent
    {
        public uint type;
        public uint flags;
        public ulong space;
        public IntPtr member_id;
        public IntPtr name;
        public IntPtr message_id;
        public IntPtr text;
        public IntPtr reply_to;
        public IntPtr link;
        public ulong at;
        public ulong edited_at;
        public int code;
        public uint automod_action;
        public uint automod_severity;
        public IntPtr automod_category;
        public IntPtr automod_matched;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct NativeMember
    {
        public IntPtr id;
        public IntPtr name;
        public IntPtr role;
        public uint flags;
        public int in_call;
        public int blocked;
    }

    internal static class UplinkNative
    {
#if UNITY_IOS && !UNITY_EDITOR
        // Linked into the player statically (Plugins/iOS/libuplink.a).
        private const string Lib = "__Internal";
#else
        // uplink.dll, libuplink.dylib or libuplink.so from Plugins/<platform>/.
        private const string Lib = "uplink";
#endif

        public const uint AbiVersion = 1;

        /// <summary>A string as the library takes it: UTF-8 and a NUL. Null stays null.</summary>
        public static byte[] Utf8(string s)
        {
            if (s == null) return null;
            var bytes = new byte[Encoding.UTF8.GetByteCount(s) + 1];
            Encoding.UTF8.GetBytes(s, 0, s.Length, bytes, 0);
            return bytes;
        }

        public static string Str(IntPtr p) => p == IntPtr.Zero ? "" : Marshal.PtrToStringUTF8(p) ?? "";

        [DllImport(Lib)] public static extern uint uplink_abi_version();
        [DllImport(Lib)] public static extern IntPtr uplink_last_error();

        [DllImport(Lib)] public static extern int uplink_keys_generate(byte[] out_, UIntPtr out_len);
        [DllImport(Lib)] public static extern int uplink_keys_id(byte[] secret_hex, byte[] out_, UIntPtr out_len);

        [DllImport(Lib)] public static extern int uplink_client_new(byte[] secret_hex, byte[] device, out IntPtr client);
        [DllImport(Lib)] public static extern void uplink_client_free(IntPtr client);
        [DllImport(Lib)] public static extern IntPtr uplink_client_id(IntPtr client);
        [DllImport(Lib)] public static extern int uplink_connect(IntPtr client, byte[] url);
        [DllImport(Lib)] public static extern int uplink_connected(IntPtr client);

        [DllImport(Lib)] public static extern int uplink_poll(IntPtr client, out NativeEvent e);

        [DllImport(Lib)] public static extern int uplink_space_create(IntPtr client, byte[] title, uint kind, byte[] name, out ulong space);
        [DllImport(Lib)] public static extern int uplink_space_join(IntPtr client, byte[] link, byte[] name, out ulong space);
        [DllImport(Lib)] public static extern int uplink_space_leave(IntPtr client, ulong space);
        [DllImport(Lib)] public static extern int uplink_space_link(IntPtr client, ulong space, byte[] out_, UIntPtr out_len, out UIntPtr needed);
        [DllImport(Lib)] public static extern int uplink_set_name(IntPtr client, ulong space, byte[] name);

        [DllImport(Lib)] public static extern int uplink_send(IntPtr client, ulong space, byte[] text, byte[] reply_to);
        [DllImport(Lib)] public static extern int uplink_edit(IntPtr client, ulong space, byte[] message_id, byte[] text);
        [DllImport(Lib)] public static extern int uplink_delete(IntPtr client, ulong space, byte[] message_id);
        [DllImport(Lib)] public static extern int uplink_typing(IntPtr client, ulong space, int on);
        [DllImport(Lib)] public static extern int uplink_may_review(IntPtr client, ulong space);
        [DllImport(Lib)] public static extern int uplink_approve(IntPtr client, ulong space, byte[] message_id);

        [DllImport(Lib)] public static extern UIntPtr uplink_member_count(IntPtr client, ulong space);
        [DllImport(Lib)] public static extern int uplink_member_at(IntPtr client, ulong space, UIntPtr index, out NativeMember member);
        [DllImport(Lib)] public static extern int uplink_block(IntPtr client, byte[] member_id, int on);
        [DllImport(Lib)] public static extern int uplink_mute_member(IntPtr client, ulong space, byte[] member_id, int on);
        [DllImport(Lib)] public static extern int uplink_mute_for_everyone(IntPtr client, ulong space, byte[] member_id, int on);
        [DllImport(Lib)] public static extern int uplink_ban(IntPtr client, ulong space, byte[] member_id, int on);

        [DllImport(Lib)] public static extern int uplink_call_join(IntPtr client, ulong space, int muted);
        [DllImport(Lib)] public static extern int uplink_call_leave(IntPtr client, ulong space);
        [DllImport(Lib)] public static extern int uplink_call_set_muted(IntPtr client, ulong space, int muted);
        [DllImport(Lib)] public static extern int uplink_call_set_push_to_talk(IntPtr client, ulong space, int on);
        [DllImport(Lib)] public static extern int uplink_call_set_talk_key(IntPtr client, ulong space, int down);
        [DllImport(Lib)] public static extern int uplink_call_talking(IntPtr client, ulong space, byte[] member_id);
        [DllImport(Lib)] public static extern int uplink_call_push_microphone(IntPtr client, ulong space, float[] samples, UIntPtr frames, uint rate);
        [DllImport(Lib)] public static extern UIntPtr uplink_call_pull_speaker(IntPtr client, ulong space, byte[] member_id, float[] out_, UIntPtr frames, uint rate);
        [DllImport(Lib)] public static extern float uplink_call_speaker_level(IntPtr client, ulong space, byte[] member_id);
        [DllImport(Lib)] public static extern int uplink_call_set_loopback(IntPtr client, ulong space, int on);
    }
}
#endif
