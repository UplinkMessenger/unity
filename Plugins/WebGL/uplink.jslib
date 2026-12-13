// Uplink for a Unity WebGL player: the C# client (Runtime/WebGL/WebGLBackend.cs) over the TypeScript SDK
// (@uplinkmessenger/uplink-sdk), which the page loads as window.UplinkSDK first (Samples~/WebGLTemplate).
//
// The same shape as the native library (uplink.h): a client, spaces by handle, and events queued here and handed over
// one by one as JSON from UplinkJS_Poll on the game's main thread. The browser plays the call itself (SpaceCall), so
// there is no PCM for the engine. Calls need SpaceCall, in the SDK from its "Calls" work on.

var UplinkLibrary = {
  $UplinkJS: {
    clients: {},
    next: 1,
    lastError: '',

    str: function (p) {
      return p ? UTF8ToString(p) : '';
    },

    ret: function (s) {
      s = s == null ? '' : String(s);
      var n = lengthBytesUTF8(s) + 1;
      var p = _malloc(n);
      stringToUTF8(s, p, n);
      return p;
    },

    fail: function (code, err) {
      UplinkJS.lastError = err && err.message ? err.message : String(err);
      return code;
    },

    sdk: function () {
      return typeof window !== 'undefined' ? window.UplinkSDK : undefined;
    },

    ev: function (type, space, more) {
      var e = {
        type: type, flags: 0, space: space || 0, memberId: '', name: '', messageId: '', text: '', replyTo: '',
        link: '', at: 0, editedAt: 0, code: 0, automodAction: 0, automodSeverity: 0, automodCategory: '',
        automodMatched: '',
      };
      if (more) for (var k in more) e[k] = more[k];
      return e;
    },

    actionCode: function (a) {
      return a === 'hold' ? 1 : a === 'block' ? 2 : 0;
    },

    verdict: function (e, v) {
      if (!v) return e;
      e.automodAction = UplinkJS.actionCode(v.action);
      e.automodSeverity = v.severity || 0;
      if (v.reasons && v.reasons[0]) {
        e.automodCategory = v.reasons[0].category || '';
        e.automodMatched = v.reasons[0].matched || '';
      }
      return e;
    },

    message: function (c, space, type, m) {
      var flags = 0;
      if (m.from === c.id) flags |= 1;
      if (m.signed) flags |= 2;
      if (m.edited) flags |= 4;
      if (m.automod && m.automod.action === 'hold') flags |= 8;
      if (m.replyTo) flags |= 512;
      var e = UplinkJS.ev(type, space, {
        flags: flags, memberId: m.from, name: m.name, messageId: m.id, text: m.text, replyTo: m.replyTo || '',
        at: m.at, editedAt: m.edited || 0,
      });
      return UplinkJS.verdict(e, m.automod);
    },

    client: function (h) {
      var c = UplinkJS.clients[h];
      if (!c) throw new Error('no such client');
      return c;
    },

    space: function (c, s) {
      var sp = c.spaces[s];
      if (!sp) throw new Error('no such space on this client');
      return sp;
    },

    dropSpace: function (c, s) {
      var sp = c.spaces[s];
      if (!sp) return;
      delete c.spaces[s];
      if (sp.call) try { sp.call.leave(); } catch (e) {}
      if (sp.offs) sp.offs.forEach(function (off) { off(); });
      if (sp.chat) try { sp.chat.close(); } catch (e) {}
    },

    openSpace: function (c, space, name) {
      var h = c.nextSpace++;
      var sp = { handle: h, space: space, chat: null, call: null, offs: [], muted: false, ptt: false, key: false, talking: {} };
      c.spaces[h] = sp;
      var U = UplinkJS.sdk();
      U.SpaceChat.open(c.hub, space, name).then(function (chat) {
        if (!c.spaces[h]) { chat.close(); return; }
        sp.chat = chat;
        c.queue.push(UplinkJS.ev(3, h, { link: space.link, name: space.name }));
        chat.messages.forEach(function (m) { if (!c.blocked[m.from]) c.queue.push(UplinkJS.message(c, h, 6, m)); });
        chat.people.forEach(function (p) { c.queue.push(UplinkJS.ev(12, h, { memberId: p.id, name: p.name })); });
        sp.offs.push(chat.on(function (e) { UplinkJS.chatSaid(c, sp, e); }));
      }, function (err) {
        delete c.spaces[h];
        c.queue.push(UplinkJS.ev(4, h, { text: String(err && err.message || err) }));
      });
      return h;
    },

    chatSaid: function (c, sp, e) {
      var h = sp.handle, q = c.queue;
      switch (e.type) {
        case 'message': if (!c.blocked[e.message.from]) q.push(UplinkJS.message(c, h, 6, e.message)); break;
        case 'edited': if (!c.blocked[e.from]) q.push(UplinkJS.ev(7, h, { memberId: e.from, messageId: e.id, text: e.text })); break;
        case 'deleted': q.push(UplinkJS.ev(8, h, { memberId: e.from, messageId: e.id })); break;
        case 'held':
          if (!c.blocked[e.message.from]) {
            var held = UplinkJS.verdict(UplinkJS.message(c, h, 9, e.message), e.verdict);
            held.flags |= 8;
            q.push(held);
          }
          break;
        case 'released': q.push(UplinkJS.ev(10, h, { memberId: e.by, messageId: e.id })); break;
        case 'hello': q.push(UplinkJS.ev(12, h, { memberId: e.person.id, name: e.person.name })); break;
        case 'left': q.push(UplinkJS.ev(13, h, { memberId: e.id })); break;
        case 'typing': if (!c.blocked[e.id]) q.push(UplinkJS.ev(14, h, { memberId: e.id, flags: e.on ? 32 : 0 })); break;
        case 'roster': q.push(UplinkJS.ev(15, h)); break;
        case 'removed':
          if (sp.call) q.push(UplinkJS.ev(17, h, { text: e.banned ? 'banned' : 'removed' }));
          q.push(UplinkJS.ev(5, h, { flags: e.banned ? 16 : 0, text: e.banned ? 'banned' : 'removed' }));
          UplinkJS.dropSpace(c, h);
          break;
      }
    },

    // What the microphone does now: muted, or held back by push-to-talk.
    applyMute: function (sp) {
      if (!sp.call) return;
      var off = sp.muted || (sp.ptt && !sp.key);
      if (off !== sp.call.muted) sp.call.setMuted(off).catch(function () {});
    },

    callSaid: function (c, sp, e) {
      var h = sp.handle, q = c.queue;
      var m = e.member;
      var flagsOf = function (m) { return (m.muted ? 128 : 0) | (m.silenced ? 256 : 0) | (m.speaking ? 64 : 0); };
      switch (e.type) {
        case 'joined': q.push(UplinkJS.ev(18, h, { memberId: m.id, name: m.name, flags: flagsOf(m) })); break;
        case 'left': delete sp.talking[e.id]; q.push(UplinkJS.ev(19, h, { memberId: e.id })); break;
        case 'member': q.push(UplinkJS.ev(20, h, { memberId: m.id, name: m.name, flags: flagsOf(m) })); break;
        case 'speaking':
          sp.talking[e.id] = e.on;
          q.push(UplinkJS.ev(21, h, { memberId: e.id, flags: e.on ? 64 : 0 }));
          break;
        case 'muted': q.push(UplinkJS.ev(22, h, { flags: (e.muted ? 128 : 0) | (e.locked ? 256 : 0) })); break;
        case 'ended':
          sp.call = null;
          sp.talking = {};
          q.push(UplinkJS.ev(17, h, { text: e.why }));
          break;
        case 'lost': break;
      }
    },
  },

  UplinkJS_Available: function () {
    return UplinkJS.sdk() ? 1 : 0;
  },

  UplinkJS_LastError: function () {
    return UplinkJS.ret(UplinkJS.lastError);
  },

  UplinkJS_GenerateKey: function () {
    return UplinkJS.ret(UplinkJS.sdk().Keys.generate().scalarHex);
  },

  UplinkJS_IdOf: function (secret) {
    try { return UplinkJS.ret(UplinkJS.sdk().Keys.fromHex(UplinkJS.str(secret)).id); }
    catch (e) { UplinkJS.fail(1, e); return UplinkJS.ret(''); }
  },

  UplinkJS_ClientNew: function (secret, device) {
    try {
      var keys = UplinkJS.sdk().Keys.fromHex(UplinkJS.str(secret));
      var h = UplinkJS.next++;
      UplinkJS.clients[h] = {
        keys: keys, id: keys.id, device: UplinkJS.str(device), hub: null, queue: [], spaces: {}, nextSpace: 1,
        blocked: {}, mutes: {},
      };
      return h;
    } catch (e) { UplinkJS.fail(1, e); return 0; }
  },

  UplinkJS_ClientFree: function (h) {
    var c = UplinkJS.clients[h];
    if (!c) return;
    Object.keys(c.spaces).forEach(function (s) { UplinkJS.dropSpace(c, s); });
    if (c.hub) try { c.hub.close(); } catch (e) {}
    delete UplinkJS.clients[h];
  },

  UplinkJS_ClientId: function (h) {
    var c = UplinkJS.clients[h];
    return UplinkJS.ret(c ? c.id : '');
  },

  UplinkJS_Connect: function (h, url) {
    try {
      var c = UplinkJS.client(h);
      if (c.hub) return UplinkJS.fail(2, 'already connected');
      UplinkJS.sdk().Hub.connect(UplinkJS.str(url), c.keys, c.device).then(function (hub) {
        if (!UplinkJS.clients[h]) { hub.close(); return; }
        c.hub = hub;
        c.queue.push(UplinkJS.ev(1, 0));
        hub.on(function (e) {
          if (e.type !== 'closed') return;
          c.hub = null;
          Object.keys(c.spaces).forEach(function (s) {
            if (c.spaces[s].call) c.queue.push(UplinkJS.ev(17, +s, { text: 'closed' }));
            UplinkJS.dropSpace(c, s);
            c.queue.push(UplinkJS.ev(5, +s, { text: 'closed' }));
          });
          c.queue.push(UplinkJS.ev(2, 0, { text: 'the connection closed', code: e.code || 0 }));
        });
      }, function (err) {
        c.queue.push(UplinkJS.ev(2, 0, { text: String(err && err.message || err) }));
      });
      return 0;
    } catch (e) { return UplinkJS.fail(1, e); }
  },

  UplinkJS_Connected: function (h) {
    var c = UplinkJS.clients[h];
    return c && c.hub ? 1 : 0;
  },

  UplinkJS_Poll: function (h) {
    var c = UplinkJS.clients[h];
    if (!c || !c.queue.length) return UplinkJS.ret('');
    return UplinkJS.ret(JSON.stringify(c.queue.shift()));
  },

  UplinkJS_SpaceCreate: function (h, title, kind, name) {
    try {
      var c = UplinkJS.client(h);
      if (!c.hub) return -UplinkJS.fail(2, 'not connected');
      var kinds = ['voice', 'text', 'open'];
      if (!kinds[kind]) return -UplinkJS.fail(1, 'not a kind of space');
      var space = UplinkJS.sdk().Space.create(UplinkJS.str(title), c.keys).withKind(kinds[kind]);
      return UplinkJS.openSpace(c, space, UplinkJS.str(name));
    } catch (e) { return -UplinkJS.fail(7, e); }
  },

  UplinkJS_SpaceJoin: function (h, link, name) {
    try {
      var c = UplinkJS.client(h);
      if (!c.hub) return -UplinkJS.fail(2, 'not connected');
      var space;
      try { space = UplinkJS.sdk().Space.fromLink(UplinkJS.str(link).trim()); }
      catch (e) { return -UplinkJS.fail(1, e); }
      return UplinkJS.openSpace(c, space, UplinkJS.str(name));
    } catch (e) { return -UplinkJS.fail(7, e); }
  },

  UplinkJS_SpaceLeave: function (h, s) {
    try {
      var c = UplinkJS.client(h);
      UplinkJS.space(c, s);
      UplinkJS.dropSpace(c, s);
      return 0;
    } catch (e) { return UplinkJS.fail(2, e); }
  },

  UplinkJS_SpaceLink: function (h, s) {
    try { return UplinkJS.ret(UplinkJS.space(UplinkJS.client(h), s).space.link); }
    catch (e) { UplinkJS.fail(2, e); return UplinkJS.ret(''); }
  },

  UplinkJS_SetName: function (h, s, name) {
    try {
      var sp = UplinkJS.space(UplinkJS.client(h), s);
      if (!sp.chat) return UplinkJS.fail(2, 'the space isn\'t joined yet');
      sp.chat.rename(UplinkJS.str(name));
      return 0;
    } catch (e) { return UplinkJS.fail(2, e); }
  },

  UplinkJS_Send: function (h, s, text, replyTo) {
    try {
      var c = UplinkJS.client(h);
      var sp = UplinkJS.space(c, s);
      if (!sp.chat) return UplinkJS.fail(2, 'the space isn\'t joined yet');
      var r = UplinkJS.str(replyTo);
      sp.chat.send(UplinkJS.str(text), r ? { replyTo: r } : {}).catch(function (err) {
        var msg = String(err && err.message || err);
        var e = UplinkJS.ev(11, +s, { text: msg });
        var blocked = /^blocked by the automod: (.*)$/.exec(msg);
        if (blocked) { e.automodAction = 2; e.automodCategory = blocked[1]; }
        c.queue.push(e);
      });
      return 0;
    } catch (e) { return UplinkJS.fail(2, e); }
  },

  UplinkJS_Edit: function (h, s, id, text) {
    try {
      var sp = UplinkJS.space(UplinkJS.client(h), s);
      sp.chat.edit(UplinkJS.str(id), UplinkJS.str(text));
      return 0;
    } catch (e) { return UplinkJS.fail(/automod/.test(String(e && e.message)) ? 4 : 3, e); }
  },

  UplinkJS_Delete: function (h, s, id) {
    try {
      UplinkJS.space(UplinkJS.client(h), s).chat.delete(UplinkJS.str(id));
      return 0;
    } catch (e) { return UplinkJS.fail(3, e); }
  },

  UplinkJS_Typing: function (h, s, on) {
    try {
      UplinkJS.space(UplinkJS.client(h), s).chat.typing(!!on);
      return 0;
    } catch (e) { return UplinkJS.fail(2, e); }
  },

  UplinkJS_MayReview: function (h, s) {
    try {
      var sp = UplinkJS.space(UplinkJS.client(h), s);
      return sp.chat && sp.chat.mayReview ? 1 : 0;
    } catch (e) { return 0; }
  },

  UplinkJS_Approve: function (h, s, id) {
    try {
      UplinkJS.space(UplinkJS.client(h), s).chat.approve(UplinkJS.str(id));
      return 0;
    } catch (e) { return UplinkJS.fail(3, e); }
  },

  UplinkJS_Members: function (h, s) {
    try {
      var c = UplinkJS.client(h);
      var sp = UplinkJS.space(c, s);
      var by = {};
      var roster = sp.chat ? sp.chat.roster : null;
      var add = function (id, name) {
        if (!by[id]) by[id] = { id: id, name: name || '', role: roster ? roster.roleOf(id).id : '', flags: 0, inCall: false, blocked: !!c.blocked[id] };
        else if (!by[id].name) by[id].name = name || '';
        return by[id];
      };
      if (sp.chat) sp.chat.people.forEach(function (p) { add(p.id, p.name).inCall = !!p.inCall; });
      if (sp.call) sp.call.members.forEach(function (m) {
        var x = add(m.id, m.name);
        x.inCall = true;
        if (m.speaking) x.flags |= 64;
        if (m.silenced) x.flags |= 256;
      });
      Object.keys(by).forEach(function (id) {
        if (c.mutes[s + ':' + id]) by[id].flags |= 128;
        if (roster && roster.banned.has(id)) by[id].flags |= 16;
      });
      return UplinkJS.ret(JSON.stringify({ items: Object.keys(by).map(function (k) { return by[k]; }) }));
    } catch (e) { UplinkJS.fail(2, e); return UplinkJS.ret(''); }
  },

  UplinkJS_Block: function (h, id, on) {
    try {
      var c = UplinkJS.client(h);
      id = UplinkJS.str(id);
      if (on) c.blocked[id] = true; else delete c.blocked[id];
      Object.keys(c.spaces).forEach(function (s) {
        var sp = c.spaces[s];
        if (sp.call) sp.call.setVolume(id, on || c.mutes[s + ':' + id] ? 0 : 1);
      });
      return 0;
    } catch (e) { return UplinkJS.fail(1, e); }
  },

  UplinkJS_MuteMember: function (h, s, id, on) {
    try {
      var c = UplinkJS.client(h);
      var sp = UplinkJS.space(c, s);
      id = UplinkJS.str(id);
      if (on) c.mutes[s + ':' + id] = true; else delete c.mutes[s + ':' + id];
      if (sp.call) sp.call.setVolume(id, on || c.blocked[id] ? 0 : 1);
      return 0;
    } catch (e) { return UplinkJS.fail(2, e); }
  },

  UplinkJS_MuteForEveryone: function (h, s, id, on) {
    try {
      UplinkJS.space(UplinkJS.client(h), s).chat.mute(UplinkJS.str(id), !!on);
      return 0;
    } catch (e) { return UplinkJS.fail(3, e); }
  },

  UplinkJS_Ban: function (h, s, id, on) {
    try {
      var chat = UplinkJS.space(UplinkJS.client(h), s).chat;
      if (on) chat.ban(UplinkJS.str(id)); else chat.unban(UplinkJS.str(id));
      return 0;
    } catch (e) { return UplinkJS.fail(3, e); }
  },

  UplinkJS_CallJoin: function (h, s, muted) {
    try {
      var c = UplinkJS.client(h);
      var sp = UplinkJS.space(c, s);
      var U = UplinkJS.sdk();
      if (!U.SpaceCall) return UplinkJS.fail(6, 'this build of the SDK has no SpaceCall');
      if (!sp.chat) return UplinkJS.fail(2, 'the space isn\'t joined yet');
      if (sp.call) return UplinkJS.fail(2, 'already in the call');
      sp.muted = !!muted;
      U.SpaceCall.join(sp.chat, { muted: sp.muted || sp.ptt }).then(function (call) {
        if (!c.spaces[s]) { call.leave(); return; }
        sp.call = call;
        sp.offs.push(call.on(function (e) { UplinkJS.callSaid(c, sp, e); }));
        c.queue.push(UplinkJS.ev(16, +s));
        call.members.forEach(function (m) {
          c.queue.push(UplinkJS.ev(18, +s, { memberId: m.id, name: m.name, flags: (m.muted ? 128 : 0) | (m.silenced ? 256 : 0) }));
          if (c.blocked[m.id] || c.mutes[s + ':' + m.id]) call.setVolume(m.id, 0);
        });
        c.queue.push(UplinkJS.ev(22, +s, { flags: (call.muted ? 128 : 0) | (call.locked ? 256 : 0) }));
      }, function (err) {
        c.queue.push(UplinkJS.ev(17, +s, { text: String(err && err.message || err) }));
      });
      return 0;
    } catch (e) { return UplinkJS.fail(2, e); }
  },

  UplinkJS_CallLeave: function (h, s) {
    try {
      var sp = UplinkJS.space(UplinkJS.client(h), s);
      if (sp.call) sp.call.leave();
      return 0;
    } catch (e) { return UplinkJS.fail(2, e); }
  },

  UplinkJS_SetMuted: function (h, s, muted) {
    try {
      var sp = UplinkJS.space(UplinkJS.client(h), s);
      sp.muted = !!muted;
      UplinkJS.applyMute(sp);
      return 0;
    } catch (e) { return UplinkJS.fail(2, e); }
  },

  UplinkJS_SetPushToTalk: function (h, s, on) {
    try {
      var sp = UplinkJS.space(UplinkJS.client(h), s);
      sp.ptt = !!on;
      UplinkJS.applyMute(sp);
      return 0;
    } catch (e) { return UplinkJS.fail(2, e); }
  },

  UplinkJS_SetTalkKey: function (h, s, down) {
    try {
      var sp = UplinkJS.space(UplinkJS.client(h), s);
      sp.key = !!down;
      UplinkJS.applyMute(sp);
      return 0;
    } catch (e) { return UplinkJS.fail(2, e); }
  },

  UplinkJS_Talking: function (h, s, id) {
    try {
      var sp = UplinkJS.space(UplinkJS.client(h), s);
      return sp.talking[UplinkJS.str(id)] ? 1 : 0;
    } catch (e) { return 0; }
  },
};

autoAddDeps(UplinkLibrary, '$UplinkJS');
mergeInto(LibraryManager.library, UplinkLibrary);
