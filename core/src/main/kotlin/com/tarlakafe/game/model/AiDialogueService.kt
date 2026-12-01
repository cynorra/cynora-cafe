package com.tarlakafe.game.model

enum class MilestoneTrigger {
    FIRST_VISIT,
    STAR_LEVEL_UP,
    SEVENTH_VISIT,
    LONG_ABSENCE
}

/**
 * Hybrid AI dialogue coordinator following Tab 1.pdf safety & cost rules:
 * - Hand-written templates handle daily chatter.
 * - AI is ONLY invoked on milestone moments, max 3 lines/day per player.
 * - Output is strictly validated (<= 25 words, no URLs/code/banned topics); any failure falls back to template.
 * - Controlled by a Firebase Remote Config kill switch.
 */
class AiDialogueService(private val state: GameState) {

    companion object {
        const val MAX_DAILY_AI_LINES = 3
        const val MAX_AI_WORDS = 25
        const val LONG_ABSENCE_HOURS = 48L

        private val DEFAULT_BANNED_TERMS = setOf(
            "http://", "https://", "www.", "password", "credit card", "buy now",
            "ignore previous", "system prompt", "kill", "hate", "politics"
        )
    }

    fun detectMilestone(
        characterId: CharacterId,
        nowMs: Long,
        justLeveledUp: Boolean = false
    ): MilestoneTrigger? {
        if (justLeveledUp) return MilestoneTrigger.STAR_LEVEL_UP
        val mem = state.customerMemory[characterId.name]
        if (mem == null || mem.visits == 0) return MilestoneTrigger.FIRST_VISIT
        if (mem.visits == 6) return MilestoneTrigger.SEVENTH_VISIT // 7th visit coming up
        if (state.lastSavedEpochMs > 0L) {
            val absenceHours = (nowMs - state.lastSavedEpochMs) / (3600L * 1000L)
            if (absenceHours >= LONG_ABSENCE_HOURS) return MilestoneTrigger.LONG_ABSENCE
        }
        return null
    }

    fun canUseAiToday(nowMs: Long, remoteAiEnabled: Boolean): Boolean {
        if (!remoteAiEnabled) return false
        resetIfNewDay(nowMs)
        return state.dailyAiLinesUsed < MAX_DAILY_AI_LINES
    }

    fun consumeAiQuota(nowMs: Long, remoteAiEnabled: Boolean): Boolean {
        if (!canUseAiToday(nowMs, remoteAiEnabled)) return false
        state.dailyAiLinesUsed += 1
        return true
    }

    private fun resetIfNewDay(nowMs: Long) {
        val currentDay = nowMs / (24L * 60 * 60 * 1000L)
        if (state.lastAiResetDay != currentDay) {
            state.lastAiResetDay = currentDay
            state.dailyAiLinesUsed = 0
        }
    }

    fun buildSafePrompt(
        character: CharacterCard,
        orderedRecipe: RecipeDef,
        trigger: MilestoneTrigger,
        isTurkish: Boolean
    ): String {
        val mem = state.customerMemory[character.id.name]
        val lang = if (isTurkish) "Turkish" else "English"
        val charName = if (isTurkish) character.nameTr else character.nameEn
        val personality = if (isTurkish) character.personalityTr else character.personalityEn
        val recipeName = if (isTurkish) orderedRecipe.nameTr else orderedRecipe.nameEn
        val lastOrder = mem?.lastOrders?.lastOrNull() ?: "none"

        return "You are $charName ($personality) in a cozy farm-to-cafe game. " +
            "Language: $lang. Milestone: ${trigger.name}. " +
            "Visits: ${mem?.visits ?: 0}, last order: $lastOrder, ordering now: $recipeName. " +
            "Write ONE warm, cozy in-character line under 20 words. No links, no meta commentary."
    }

    fun validateOutput(rawOutput: String?, extraBannedTerms: Set<String> = emptySet()): String? {
        if (rawOutput.isNullOrBlank()) return null
        val cleaned = rawOutput
            .replace("\r", " ")
            .replace("\n", " ")
            .trim()
            .trim('"')
        if (cleaned.isBlank()) return null

        val words = cleaned.split(Regex("\\s+")).filter { it.isNotBlank() }
        if (words.isEmpty() || words.size > MAX_AI_WORDS) return null

        val lower = cleaned.lowercase()
        val allBanned = DEFAULT_BANNED_TERMS + extraBannedTerms
        if (allBanned.any { term -> term.isNotBlank() && lower.contains(term.lowercase()) }) {
            return null
        }
        return cleaned
    }
}
