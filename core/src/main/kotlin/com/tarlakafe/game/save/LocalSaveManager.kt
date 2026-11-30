package com.tarlakafe.game.save

import com.badlogic.gdx.Gdx
import com.badlogic.gdx.utils.Json
import com.badlogic.gdx.utils.JsonWriter
import com.tarlakafe.game.model.GameState
import java.util.zip.CRC32

/**
 * Local JSON save manager with CRC32 checksum wrapper and 10-minute cloud sync throttle.
 */
class LocalSaveManager(
    private val fileName: String = "tarla_kafe_save.json"
) {
    data class SaveEnvelope(
        var checksum: Long = 0L,
        var payload: String = ""
    )

    private val json = Json().apply {
        setOutputType(JsonWriter.OutputType.json)
        setUsePrototypes(false)
    }

    var isDirty: Boolean = false
        private set

    var lastCloudSyncEpochMs: Long = 0L
        private set

    fun serialize(state: GameState): String {
        val payload = json.toJson(state)
        val envelope = SaveEnvelope(
            checksum = computeChecksum(payload),
            payload = payload
        )
        return json.toJson(envelope)
    }

    fun deserialize(raw: String): GameState? {
        return try {
            val envelope = json.fromJson(SaveEnvelope::class.java, raw) ?: return null
            if (envelope.payload.isBlank()) return null
            if (computeChecksum(envelope.payload) != envelope.checksum) return null
            json.fromJson(GameState::class.java, envelope.payload)
        } catch (_: Exception) {
            null
        }
    }

    fun loadLocal(): GameState {
        val file = Gdx.files?.local(fileName) ?: return GameState()
        if (!file.exists()) return GameState()
        return deserialize(file.readString("UTF-8")) ?: GameState()
    }

    fun saveLocal(state: GameState, nowMs: Long = System.currentTimeMillis()): String {
        state.lastSavedEpochMs = nowMs
        val raw = serialize(state)
        Gdx.files?.local(fileName)?.writeString(raw, false, "UTF-8")
        isDirty = true
        return raw
    }

    fun shouldSyncToCloud(nowMs: Long = System.currentTimeMillis()): Boolean {
        return isDirty && (nowMs - lastCloudSyncEpochMs >= CLOUD_SYNC_INTERVAL_MS)
    }

    fun markCloudSynced(nowMs: Long = System.currentTimeMillis()) {
        isDirty = false
        lastCloudSyncEpochMs = nowMs
    }

    private fun computeChecksum(payload: String): Long {
        val crc = CRC32()
        crc.update(payload.toByteArray(Charsets.UTF_8))
        return crc.value
    }

    companion object {
        const val CLOUD_SYNC_INTERVAL_MS = 10 * 60 * 1000L
    }
}
