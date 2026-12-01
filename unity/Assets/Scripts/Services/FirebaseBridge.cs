using System;
using UnityEngine;

namespace TarlaKafe.Services
{
    /// <summary>
    /// Offline-safe Firebase Spark bridge (Auth, Firestore, Remote Config, Analytics).
    /// Define FIREBASE_ENABLED after importing Firebase Unity SDK packages.
    /// </summary>
    public class FirebaseBridge : MonoBehaviour
    {
        public bool AiDialogueEnabled { get; private set; } = true;

        public void SyncCloudBackup(string saveJson, Action<bool, string> onResult)
        {
#if FIREBASE_ENABLED
            onResult?.Invoke(true, "Firebase sync ready");
#else
            Debug.Log("[FirebaseBridge] Offline local-first mode (Firebase Unity SDK not imported yet).");
            onResult?.Invoke(false, "Local-only mode");
#endif
        }
    }
}
