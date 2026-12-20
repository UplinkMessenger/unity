// Offline lifecycle regression tests. Compile the actual component against small engine and client stand-ins.
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Uplink;

namespace UnityEngine
{
    public class MonoBehaviour
    {
        public bool enabled = true;
        protected object gameObject => this;
        protected static void DontDestroyOnLoad(object o) {}
    }
    public class TooltipAttribute : Attribute { public TooltipAttribute(string text) {} }
    public class AddComponentMenuAttribute : Attribute { public AddComponentMenuAttribute(string text) {} }
    public class DefaultExecutionOrderAttribute : Attribute { public DefaultExecutionOrderAttribute(int order) {} }
    public static class Debug { public static void LogError(string message) {} }
    public static class PlayerPrefs
    {
        public static readonly Dictionary<string,string> Data = new();
        public static bool HasKey(string key) => Data.ContainsKey(key);
        public static string GetString(string key, string fallback) => Data.GetValueOrDefault(key, fallback);
        public static void DeleteKey(string key) => Data.Remove(key);
        public static void Save() {}
    }
}

namespace Uplink
{
    public class UplinkException : Exception {}
    public class UplinkClient : IDisposable
    {
        public const string DefaultHub = "unused";
        private static int counter;
        public readonly string Id;
        public bool Disposed;
        public UplinkClient(string key, string device)
        {
            if (key.Length != 64) throw new UplinkException();
            Id = key;
        }
        public static string GenerateKey() => (++counter).ToString("x64");
        public void Connect(string hub) {}
        public void Poll() {}
        public void Dispose() => Disposed = true;
    }
}

class Store : IUplinkPlayerKeyStore
{
    public readonly Dictionary<string,string> Keys = new();
    public bool Offline, FailSave, LoseSave;
    public string Load(string player) => Offline ? throw new InvalidOperationException() : Keys.GetValueOrDefault(player);
    public bool TryCreate(string player, string secret) => !FailSave && (LoseSave || Keys.TryAdd(player, secret));
}

class Program
{
    static void Check(bool value) { if (!value) throw new Exception("Failed assertion"); }
    static void Fails(Action action)
    {
        try { action(); }
        catch (InvalidOperationException) { return; }
        catch (UplinkException) { return; }
        throw new Exception("Operation should have failed");
    }
    static void Awake(UplinkClientBehaviour b) =>
        typeof(UplinkClientBehaviour).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(b, null);

    static void Main()
    {
        var a = new UplinkClientBehaviour();
        var b = new UplinkClientBehaviour();
        Awake(a);
        Awake(b);
        Check(a.Client.Id != b.Client.Id && PlayerPrefs.Data.Count == 0);
        var store = new Store();
        a.SelectPlayer("one", store);
        var one = a.Client;
        a.SelectPlayer("two", store);
        Check(one.Disposed && one.Id != a.Client.Id);
        b.SelectPlayer("one", store);
        Check(one.Id == b.Client.Id);
        b.SignOut();
        Check(b.Client == null);
        Fails(b.Connect);

        store.Offline = true;
        Fails(() => a.SelectPlayer("one", store));
        Check(a.Client == null && store.Keys["one"] == one.Id);
        store.Offline = false;
        store.Keys["bad"] = "corrupt";
        Fails(() => a.SelectPlayer("bad", store));
        Check(store.Keys["bad"] == "corrupt");

        var prior = UplinkClient.GenerateKey();
        PlayerPrefs.Data[a.keyPref] = prior;
        var c = new UplinkClientBehaviour();
        Awake(c);
        Check(c.Client == null);
        Fails(() => c.SelectPlayer("one", store, true));
        store.FailSave = true;
        Fails(() => c.SelectPlayer("legacy", store, true));
        store.FailSave = false;
        store.LoseSave = true;
        Fails(() => c.SelectPlayer("legacy", store, true));
        Check(PlayerPrefs.HasKey(c.keyPref));
        store.LoseSave = false;
        c.SelectPlayer("legacy", store, true);
        Check(!PlayerPrefs.HasKey(c.keyPref) && c.Client.Id == prior && store.Keys["legacy"] == prior);
        var d = new UplinkClientBehaviour();
        d.SelectPlayer("one", store);
        Awake(d);
        Check(d.Client.Id == one.Id);
        Console.WriteLine("Unity identity lifecycle checks passed.");
    }
}
