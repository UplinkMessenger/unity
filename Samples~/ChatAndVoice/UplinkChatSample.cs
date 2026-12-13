using System.Collections.Generic;
using UnityEngine;

namespace Uplink.Samples
{
    /// <summary>
    /// Uplink's chat and voice in one screen (IMGUI, so it needs nothing else): connect, make a voice space or join one
    /// by its link, chat, see the automod's holds, mute, block and ban, and come into the call. Every player in the call
    /// gets a cube with their voice on it, round the camera, so you hear each from where their cube is.
    ///
    /// Put it on an empty GameObject in any scene (UplinkChatSample.unity is one): it adds the Uplink components it needs.
    /// </summary>
    public sealed class UplinkChatSample : MonoBehaviour
    {
        public string hubUrl = UplinkClient.DefaultHub;
        public string playerName = "Player";

        private UplinkClientBehaviour _holder;
        private UplinkMicrophone _mic;
        private UplinkCallSpeakers _speakers;
        private UplinkClient _c;

        private ulong _space;
        private string _link = "";
        private string _joinLink = "";
        private string _draft = "";
        private string _status = "Not connected";
        private bool _inCall;
        private bool _muted;
        private bool _ptt;
        private bool _loopback;
        private Vector2 _scrollChat;
        private Vector2 _scrollMembers;
        private readonly List<Line> _lines = new List<Line>();
        private readonly List<UplinkMember> _members = new List<UplinkMember>();
        private readonly Dictionary<string, GameObject> _cubes = new Dictionary<string, GameObject>();
        private float _membersAt;

        private sealed class Line
        {
            public string Id, From, Name, Text;
            public bool Mine, Held, Edited;
            public string Why;
        }

        private void Awake()
        {
            _holder = GetComponent<UplinkClientBehaviour>();
            if (_holder == null)
            {
                _holder = gameObject.AddComponent<UplinkClientBehaviour>();
                _holder.device = "Uplink Unity sample";
            }
            // Connected from the button, to the address typed.
            _holder.connectOnStart = false;
            // Not `??`: a missing component is Unity's own null, which `??` doesn't see.
            _mic = GetComponent<UplinkMicrophone>();
            if (_mic == null) _mic = gameObject.AddComponent<UplinkMicrophone>();
            _speakers = GetComponent<UplinkCallSpeakers>();
            if (_speakers == null) _speakers = gameObject.AddComponent<UplinkCallSpeakers>();
            _speakers.PlaceSpeaker = Place;

            if (Camera.main == null)
            {
                var cam = new GameObject("Main Camera") { tag = "MainCamera" };
                cam.AddComponent<Camera>().transform.position = new Vector3(0, 1, -10);
            }
            if (FindObjectOfType<AudioListener>() == null) Camera.main.gameObject.AddComponent<AudioListener>();
        }

        private void Start()
        {
            _c = _holder.Client;
            if (_c == null)
            {
                _status = "The native library didn't load: see the Console and TESTING.md";
                return;
            }
            _c.Connected += () => _status = "Connected as " + _c.Id.Substring(0, 8);
            _c.Disconnected += (why, code) =>
            {
                _status = $"Disconnected: {why} ({code})";
                _space = 0;
                _inCall = false;
            };
            _c.SpaceJoined += (space, link) =>
            {
                if (space != _space) return;
                _link = link;
                _status = "In the space";
            };
            _c.SpaceLeft += (space, why) =>
            {
                if (space != _space) return;
                _status = "Out of the space: " + why;
                _space = 0;
                _inCall = false;
            };
            _c.MessageReceived += e => Upsert(e, held: e.Has(UplinkFlags.Held));
            _c.MessageHeld += e => Upsert(e, held: true);
            _c.MessageEdited += e =>
            {
                var l = _lines.Find(x => x.Id == e.MessageId && x.From == e.MemberId);
                if (l != null)
                {
                    l.Text = e.Text;
                    l.Edited = true;
                }
            };
            _c.MessageDeleted += e => _lines.RemoveAll(x => x.Id == e.MessageId && x.From == e.MemberId);
            _c.SendFailed += e => _lines.Add(new Line
            {
                Name = "(not sent)",
                Text = e.AutomodAction == UplinkAutomodAction.Block ? $"the automod blocked it: {e.AutomodCategory}" : e.Text,
            });
            _c.EventReceived += e =>
            {
                if (e.Type == UplinkEventType.CallJoined && e.Space == _space) _inCall = true;
                if (e.Type == UplinkEventType.CallLeft && e.Space == _space)
                {
                    _inCall = false;
                    _status = "Out of the call: " + e.Text;
                }
                if (e.Type == UplinkEventType.CallMuted && e.Space == _space) _muted = e.Has(UplinkFlags.Muted);
                if (e.Type == UplinkEventType.CallMemberLeft || e.Type == UplinkEventType.CallLeft) DropCube(e.MemberId, e.Type == UplinkEventType.CallLeft);
            };
        }

        private void Upsert(UplinkEvent e, bool held)
        {
            var l = _lines.Find(x => x.Id == e.MessageId && x.From == e.MemberId);
            if (l == null)
            {
                l = new Line { Id = e.MessageId, From = e.MemberId };
                _lines.Add(l);
            }
            l.Name = e.Name;
            l.Text = e.Text;
            l.Mine = e.Mine;
            l.Edited = e.Has(UplinkFlags.Edited);
            l.Held = held;
            l.Why = held ? $"{e.AutomodCategory} {e.AutomodMatched}".Trim() : null;
            _scrollChat.y = float.MaxValue;
        }

        // Each player's voice on a cube round the camera; loopback's (this client's own) to the right.
        private Transform Place(ulong space, string memberId)
        {
            if (_cubes.TryGetValue(memberId, out var had)) return had.transform;
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "Player " + memberId.Substring(0, 8);
            int i = _cubes.Count;
            float angle = memberId == _c.Id ? 0f : Mathf.PI * (0.25f + 0.5f * (i % 4)) + i / 4 * 0.3f;
            var at = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            cube.transform.position = at + new Vector3(Mathf.Cos(angle) * 4f, 0, 6f + Mathf.Sin(angle) * 4f);
            _cubes[memberId] = cube;
            return cube.transform;
        }

        private void DropCube(string memberId, bool all)
        {
            if (all)
            {
                foreach (var c in _cubes.Values) Destroy(c);
                _cubes.Clear();
                return;
            }
            if (_cubes.TryGetValue(memberId, out var cube))
            {
                Destroy(cube);
                _cubes.Remove(memberId);
            }
        }

        private void Update()
        {
            if (_c == null || _space == 0) return;
            // The members list, now and then.
            if (Time.unscaledTime - _membersAt > 0.5f)
            {
                _membersAt = Time.unscaledTime;
                _c.Members(_space, _members);
            }
            // Talking players' cubes grow.
            foreach (var kv in _cubes)
            {
                bool talking = _c.IsTalking(_space, kv.Key);
                kv.Value.transform.localScale = Vector3.one * (talking ? 1.3f : 1f);
            }
        }

        private void Try(System.Action a)
        {
            try
            {
                a();
            }
            catch (UplinkException e)
            {
                _status = e.Message;
            }
        }

        private void OnGUI()
        {
            if (_c == null)
            {
                GUILayout.Label(_status);
                return;
            }
            GUILayout.BeginArea(new Rect(10, 10, Screen.width - 20, Screen.height - 20));
            GUILayout.Label(_status);

            if (!_c.IsConnected)
            {
                GUILayout.BeginHorizontal();
                hubUrl = GUILayout.TextField(hubUrl, GUILayout.Width(320));
                if (GUILayout.Button("Connect", GUILayout.Width(100)))
                {
                    _holder.hubUrl = hubUrl;
                    Try(() => _c.Connect(hubUrl));
                    _status = "Connecting…";
                }
                GUILayout.EndHorizontal();
                GUILayout.EndArea();
                return;
            }

            if (_space == 0)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("Your name", GUILayout.Width(80));
                playerName = GUILayout.TextField(playerName, GUILayout.Width(200));
                GUILayout.EndHorizontal();
                if (GUILayout.Button("Make a voice space", GUILayout.Width(200)))
                    Try(() => _space = _c.CreateSpace("Unity sample", UplinkSpaceKind.Voice, playerName));
                GUILayout.BeginHorizontal();
                _joinLink = GUILayout.TextField(_joinLink, GUILayout.Width(500));
                if (GUILayout.Button("Join by link", GUILayout.Width(120)))
                    Try(() => _space = _c.JoinSpace(_joinLink, playerName));
                GUILayout.EndHorizontal();
                GUILayout.EndArea();
                return;
            }

            GUILayout.BeginHorizontal();
            GUILayout.Label("Link: " + (_link.Length > 60 ? _link.Substring(0, 60) + "…" : _link));
            if (GUILayout.Button("Copy link", GUILayout.Width(90))) GUIUtility.systemCopyBuffer = _link;
            if (GUILayout.Button("Leave", GUILayout.Width(70)))
            {
                Try(() => _c.LeaveSpace(_space));
                _space = 0;
                _inCall = false;
                _lines.Clear();
                DropCube(null, true);
                GUILayout.EndHorizontal();
                GUILayout.EndArea();
                return;
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            // Chat.
            GUILayout.BeginVertical(GUILayout.Width(Screen.width * 0.6f));
            _scrollChat = GUILayout.BeginScrollView(_scrollChat, GUILayout.Height(Screen.height - 200));
            bool review = _c.MayReview(_space);
            foreach (var l in _lines.ToArray())
            {
                GUILayout.BeginHorizontal();
                string mark = l.Held ? $" [held: {l.Why}]" : "";
                GUILayout.Label($"{l.Name}: {l.Text}{(l.Edited ? " (edited)" : "")}{mark}");
                if (l.Held && review && !l.Mine && GUILayout.Button("Let through", GUILayout.Width(90)))
                    Try(() => _c.Approve(_space, l.Id));
                if (l.Mine && l.Id != null && GUILayout.Button("Delete", GUILayout.Width(60)))
                    Try(() => _c.Delete(_space, l.Id));
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.BeginHorizontal();
            GUI.SetNextControlName("draft");
            _draft = GUILayout.TextField(_draft);
            bool enter = Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Return && GUI.GetNameOfFocusedControl() == "draft";
            if ((GUILayout.Button("Send", GUILayout.Width(70)) || enter) && _draft.Trim().Length > 0)
            {
                string text = _draft;
                _draft = "";
                Try(() => _c.Send(_space, text));
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            // Members and the call.
            GUILayout.BeginVertical();
            if (!_inCall)
            {
                if (GUILayout.Button("Join the call")) Try(() => _c.JoinCall(_space, muted: false));
            }
            else
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Leave the call")) Try(() => _c.LeaveCall(_space));
                bool m = GUILayout.Toggle(_muted, "Muted");
                if (m != _muted) Try(() => _c.SetMuted(_space, m));
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                bool p = GUILayout.Toggle(_ptt, "Push to talk (hold V)");
                if (p != _ptt)
                {
                    _ptt = p;
                    _mic.pushToTalk = p;
                }
                bool lb = GUILayout.Toggle(_loopback, "Hear myself (loopback)");
                if (lb != _loopback)
                {
                    _loopback = lb;
                    Try(() => _c.SetLoopback(_space, lb));
                    // Loopback's speaker is this client's own id.
                    if (lb) _speakers.Add(_space, _c.Id);
                    else
                    {
                        _speakers.Remove(_space, _c.Id);
                        DropCube(_c.Id, false);
                    }
                }
                GUILayout.EndHorizontal();
                GUILayout.Label(_c.IsTalking(_space, _c.Id) ? "You are talking" : " ");
            }
            GUILayout.Label("Members");
            _scrollMembers = GUILayout.BeginScrollView(_scrollMembers);
            foreach (var mem in _members)
            {
                if (mem.Id == _c.Id) continue;
                GUILayout.BeginHorizontal();
                string flags = (mem.InCall ? " [in call]" : "") + (mem.Has(UplinkFlags.Silenced) ? " (silenced)" : "") + (mem.Blocked ? " (blocked)" : "");
                GUILayout.Label($"{(string.IsNullOrEmpty(mem.Name) ? mem.Id.Substring(0, 8) : mem.Name)} · {mem.Role}{flags}");
                bool mutedHere = mem.Has(UplinkFlags.Muted);
                if (GUILayout.Button(mutedHere ? "Unmute" : "Mute", GUILayout.Width(70)))
                    Try(() => _c.MuteMember(_space, mem.Id, !mutedHere));
                if (GUILayout.Button(mem.Blocked ? "Unblock" : "Block", GUILayout.Width(70)))
                    Try(() => _c.Block(mem.Id, !mem.Blocked));
                if (GUILayout.Button("Mute all", GUILayout.Width(70)))
                    Try(() => _c.MuteForEveryone(_space, mem.Id, !mem.Has(UplinkFlags.Silenced)));
                if (GUILayout.Button("Ban", GUILayout.Width(50)))
                    Try(() => _c.Ban(_space, mem.Id));
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }
    }

    internal static class MemberFlags
    {
        public static bool Has(this UplinkMember m, UplinkFlags f) => (m.Flags & f) == f;
    }
}
