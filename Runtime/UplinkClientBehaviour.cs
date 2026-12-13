using System;
using UnityEngine;

namespace Uplink
{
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

        [Tooltip("Where the player's key is kept between runs (PlayerPrefs). Empty: a new key each run. Set Secret from your own save before Awake to keep it elsewhere.")]
        public string keyPref = "uplink.secret";

        public bool connectOnStart = true;
        public bool dontDestroyOnLoad = true;

        /// <summary>The player's key. Set it before this component's Awake to use your own; else it is read from (or made into) PlayerPrefs.</summary>
        [NonSerialized] public string Secret;

        public UplinkClient Client { get; private set; }

        /// <summary>The first in the scene, for scripts that don't hold a reference.</summary>
        public static UplinkClientBehaviour Instance { get; private set; }

        private void Awake()
        {
            if (Instance == null) Instance = this;
            if (dontDestroyOnLoad) DontDestroyOnLoad(gameObject);
            if (string.IsNullOrEmpty(Secret) && !string.IsNullOrEmpty(keyPref)) Secret = PlayerPrefs.GetString(keyPref, "");
            try
            {
                if (string.IsNullOrEmpty(Secret))
                {
                    Secret = UplinkClient.GenerateKey();
                    if (!string.IsNullOrEmpty(keyPref))
                    {
                        PlayerPrefs.SetString(keyPref, Secret);
                        PlayerPrefs.Save();
                    }
                }
                Client = new UplinkClient(Secret, device);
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
        }

        private void Start()
        {
            if (connectOnStart && Client != null) Connect();
        }

        public void Connect()
        {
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
            Client?.Dispose();
            Client = null;
        }

        private void OnApplicationQuit()
        {
            Client?.Dispose();
        }
    }
}
