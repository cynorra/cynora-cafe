package com.tarlakafe.app.services

import android.content.Context
import android.os.Bundle
import com.google.firebase.FirebaseApp
import com.google.firebase.analytics.FirebaseAnalytics
import com.google.firebase.auth.FirebaseAuth
import com.google.firebase.firestore.FirebaseFirestore
import com.google.firebase.firestore.SetOptions
import com.google.firebase.remoteconfig.FirebaseRemoteConfig
import com.google.firebase.remoteconfig.FirebaseRemoteConfigSettings
import com.tarlakafe.game.platform.RemoteConfigSnapshot

/**
 * Offline-safe Firebase Spark bridge (Anonymous Auth, Firestore backup, Remote Config, Analytics).
 * Gracefully degrades until android/google-services.json is added.
 */
class FirebaseSyncManager(private val context: Context) {

    @Volatile
    private var cachedConfig: RemoteConfigSnapshot = RemoteConfigSnapshot()

    fun isConfigured(): Boolean = FirebaseApp.getApps(context).isNotEmpty()

    fun initializeRemoteConfig() {
        if (!isConfigured()) return
        try {
            val rc = FirebaseRemoteConfig.getInstance()
            val settings = FirebaseRemoteConfigSettings.Builder()
                .setMinimumFetchIntervalInSeconds(3600)
                .build()
            rc.setConfigSettingsAsync(settings)
            rc.setDefaultsAsync(
                mapOf(
                    "ai_dialogue_enabled" to true,
                    "seasonal_bonus_multiplier" to 1.20
                )
            )
            rc.fetchAndActivate().addOnCompleteListener {
                cachedConfig = RemoteConfigSnapshot(
                    aiDialogueEnabled = rc.getBoolean("ai_dialogue_enabled"),
                    seasonalBonusMultiplier = rc.getDouble("seasonal_bonus_multiplier").toFloat()
                        .coerceIn(1.0f, 2.0f)
                )
            }
        } catch (_: Throwable) {
            // Keep safe defaults when offline or unconfigured
        }
    }

    fun currentRemoteConfig(): RemoteConfigSnapshot = cachedConfig

    fun testConnection(onResult: (ok: Boolean, message: String) -> Unit) {
        if (!isConfigured()) {
            onResult(false, "google-services.json bekleniyor (android/ klasörüne ekleyin)")
            return
        }

        val auth = FirebaseAuth.getInstance()
        val current = auth.currentUser
        if (current != null) {
            pingFirestore(current.uid, onResult)
        } else {
            auth.signInAnonymously()
                .addOnSuccessListener { result ->
                    val uid = result.user?.uid ?: "unknown"
                    pingFirestore(uid, onResult)
                }
                .addOnFailureListener { err ->
                    onResult(false, "Auth error: ${err.localizedMessage}")
                }
        }
    }

    private fun pingFirestore(uid: String, onResult: (ok: Boolean, message: String) -> Unit) {
        val db = FirebaseFirestore.getInstance()
        val data = mapOf("lastPingMs" to System.currentTimeMillis())
        db.collection("players").document(uid)
            .set(data, SetOptions.merge())
            .addOnSuccessListener {
                onResult(true, "Auth + Firestore OK ($uid)")
            }
            .addOnFailureListener { err ->
                onResult(false, "Firestore error: ${err.localizedMessage}")
            }
    }

    fun uploadSave(saveJson: String, onResult: (ok: Boolean, message: String) -> Unit) {
        if (!isConfigured()) {
            onResult(false, "Firebase not configured")
            return
        }
        val uid = FirebaseAuth.getInstance().currentUser?.uid
        if (uid == null) {
            onResult(false, "Not signed in")
            return
        }
        val payload = mapOf(
            "saveJson" to saveJson,
            "updatedAtMs" to System.currentTimeMillis()
        )
        FirebaseFirestore.getInstance()
            .collection("players")
            .document(uid)
            .set(payload, SetOptions.merge())
            .addOnSuccessListener { onResult(true, "Synced") }
            .addOnFailureListener { err -> onResult(false, err.localizedMessage ?: "Sync error") }
    }

    fun logEvent(name: String, params: Map<String, String>) {
        if (!isConfigured()) return
        val bundle = Bundle().apply {
            params.forEach { (k, v) -> putString(k, v) }
        }
        FirebaseAnalytics.getInstance(context).logEvent(name, bundle)
    }
}
