using System;
using UnityEngine;

namespace Uplink
{
    /// <summary>A platform-protected, per-player store provided by the game. Load returns null only for a new
    /// player and throws on read failure. TryCreate must never overwrite a key and returns true after durable save.</summary>
    public interface IUplinkPlayerKeyStore
    {
        string Load(string player);
        bool TryCreate(string player, string secret);
    }

    /// <summary>
    /// Holds an <see cref="UplinkClient"/> in a scene: makes it with the player's key, connects, and polls it every
    /// Update on the main thread. Subscribe to <see cref="Client"/>'s events in Awake or Start of your own scripts.
    /// </summary>
    [AddComponentMenu("Uplink/Uplink Client")]
    [DefaultExecutionOrder(-100)]
    public sealed class UplinkClientBehaviour : MonoBehaviour
    {
        [Tooltip("The hub to connect to: wss://satellite.im/hub, or ws://127.0.0.1:8811/hub for a relay on this machine.")]
        public string hubUrl = UplinkClient.DefaultHub;

        [Tooltip("This install's name on the hub: the game's name, say. 64 characters at most.")]
        public string device = "Unity";

        [Tooltip("Old PlayerPrefs name, used only for explicit migration. By default this component creates a session-only key.")]
        public string keyPref = "uplink.secret";

        public bool connectOnStart = true;
        public bool dontDestroyOnLoad = true;

        /// <summary>Optional identity from your own protected storage. Consumed on Awake and never persisted here.</summary>
        [NonSerialized] public string Secret;

        public UplinkClient Client { get; private set; }
        private bool identityChosen;

        /// <summary>The first in the scene, for scripts that don't hold a reference.</summary>
        public static UplinkClientBehaviour Instance { get; private set; }

        private void Awake()
        {
            if (Instance == null) Instance = this;
            if (dontDestroyOnLoad) DontDestroyOnLoad(gameObject);
            try
            {
                if (identityChosen) return; // Another component selected a player before Awake.
                if (Secret != null) Client = new UplinkClient(Secret, device);
                else if (HasLegacy)
                {
                    Debug.LogError("Uplink: an old player key exists. Use SelectPlayer with migration or explicitly StartSession.");
                    enabled = false;
                }
                else StartSession();
            }
            catch (DllNotFoundException e)
            {
                Debug.LogError($"Uplink: the native library wasn't found ({e.Message}). Put uplink.dll in the package's Plugins/Windows/x86_64 (TESTING.md).");
                enabled = false;
            }
            catch (EntryPointNotFoundException e)
            {
                Debug.LogError($"Uplink: the native library is another version ({e.Message}).");
                enabled = false;
            }
            catch (UplinkException e)
            {
                Debug.LogError($"Uplink: {e.Message}");
                enabled = false;
            }
            finally { Secret = null; }
        }

        private bool HasLegacy => !string.IsNullOrEmpty(keyPref) && PlayerPrefs.HasKey(keyPref);

        /// <summary>Discard this session. The game's protected player record stays available for the next sign-in.</summary>
        public void SignOut()
        {
            identityChosen = true;
            Secret = null;
            Client?.Dispose();
            Client = null;
        }

        /// <summary>A fresh identity for this component's lifetime. No disk writes.</summary>
        public void StartSession()
        {
            SignOut();
            Client = new UplinkClient(UplinkClient.GenerateKey(), device);
            enabled = true;
        }

        /// <summary>Choose before connecting. Pass migrateLegacy only after confirming the old local key belongs to
        /// this player. A failed read, save or migration leaves the client signed out and the prior record intact.</summary>
        public void SelectPlayer(string player, IUplinkPlayerKeyStore store, bool migrateLegacy = false)
        {
            SignOut();
            if (string.IsNullOrWhiteSpace(player)) throw new ArgumentException("A player id is required.", nameof(player));
            if (store == null) throw new ArgumentNullException(nameof(store));
            string saved = store.Load(player);
            string legacy = null;
            if (migrateLegacy)
            {
                if (!HasLegacy) throw new InvalidOperationException("The prior player key is unavailable.");
                legacy = PlayerPrefs.GetString(keyPref, "");
                if (saved != null && saved != legacy) throw new InvalidOperationException("This player already has another key.");
            }
            else if (saved == null && HasLegacy)
                throw new InvalidOperationException("Resolve the prior player key before creating a new identity.");

            string secret = saved ?? legacy ?? UplinkClient.GenerateKey();
            // The native or WebGL backend validates the full key before the store is touched.
            var next = new UplinkClient(secret, device);
            try
            {
                if (saved == null && (!store.TryCreate(player, secret) || store.Load(player) != secret))
                    throw new InvalidOperationException("Unable to confirm the saved player key.");
                if (legacy != null)
                {
                    PlayerPrefs.DeleteKey(keyPref);
                    PlayerPrefs.Save();
                    if (HasLegacy) throw new InvalidOperationException("The prior key could not be removed.");
                }
                Client = next;
                enabled = true;
            }
            catch
            {
                next.Dispose();
                throw;
            }
        }

        private void Start()
        {
            if (connectOnStart && Client != null) Connect();
        }

        public void Connect()
        {
            if (Client == null) throw new InvalidOperationException("Select a player or start a session first.");
            try
            {
                Client.Connect(hubUrl);
            }
            catch (UplinkException e)
            {
                Debug.LogError($"Uplink: couldn't connect: {e.Message}");
            }
        }

        private void Update()
        {
            Client?.Poll();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            SignOut();
        }

        private void OnApplicationQuit() => SignOut();
    }
}
