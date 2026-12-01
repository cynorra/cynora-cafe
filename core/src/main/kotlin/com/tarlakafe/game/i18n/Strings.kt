package com.tarlakafe.game.i18n

import com.tarlakafe.game.model.CharacterCard
import com.tarlakafe.game.model.CropDef
import com.tarlakafe.game.model.RecipeDef

/**
 * Default language: English (en-US). Switches to Turkish when device locale is tr.
 */
class Strings(val isTurkish: Boolean) {
    val appTitle: String get() = if (isTurkish) "Tarla & Kafe" else "Farm & Cafe"
    val tagline: String get() = if (isTurkish) "Müşterin seni hatırlıyor" else "Your customers remember you"

    val tabFarm: String get() = if (isTurkish) "Tarla" else "Farm"
    val tabKitchen: String get() = if (isTurkish) "Mutfak" else "Kitchen"
    val tabCafe: String get() = if (isTurkish) "Kafe" else "Cafe"
    val tabInvest: String get() = if (isTurkish) "Yatırım" else "Invest"
    val tabNotebook: String get() = if (isTurkish) "Defter" else "Regulars"

    val welcomeBackTitle: String get() = if (isTurkish) "Kafeye Hoş Geldin!" else "Welcome Back!"
    val claimCoinsBtn: String get() = if (isTurkish) "Kazancı Al" else "Collect"
    val claimDoubleAdBtn: String get() = if (isTurkish) "2x (Reklam)" else "2x (Ad)"

    val selectSeedLabel: String get() = if (isTurkish) "Ekecek tohumu seç:" else "Select seed to plant:"
    val plotEmpty: String get() = if (isTurkish) "Boş Parsel - Ekmek için dokun" else "Empty Plot - Tap to Plant"
    val plotReady: String get() = if (isTurkish) "HAZIR! Hasat et" else "READY! Tap to Harvest"
    val waterBtn: String get() = if (isTurkish) "Sula (-%25)" else "Water (-25%)"
    val speedGemBtn: String get() = if (isTurkish) "1 Elmas" else "1 Gem"
    val speedAdBtn: String get() = if (isTurkish) "Reklamla Bitir" else "Ad Finish"

    val cookBtn: String get() = if (isTurkish) "Pişir" else "Cook"
    val onMenuBadge: String get() = if (isTurkish) "[Menüde]" else "[On Menu]"
    val addMenuBtn: String get() = if (isTurkish) "Menüye Koy" else "Add Menu"
    val removeMenuBtn: String get() = if (isTurkish) "Menüden Çıkar" else "Remove"
    val seasonalBadge: String get() = if (isTurkish) "MEVSİM +%20" else "SEASONAL +20%"

    val serveBtn: String get() = if (isTurkish) "Servis Et" else "Serve"
    val shareCafeBtn: String get() = if (isTurkish) "Kafeyi Paylaş" else "Share Cafe"
    val shareQuoteBtn: String get() = if (isTurkish) "Sözü Paylaş" else "Share Quote"

    val farmInvestmentsTitle: String get() = if (isTurkish) "Tarla Yatırımları" else "Farm Investments"
    val cafeInvestmentsTitle: String get() = if (isTurkish) "Kafe & Dekor Yatırımları" else "Cafe & Decor Investments"
    val buyBtn: String get() = if (isTurkish) "Al" else "Buy"
    val ownedLabel: String get() = if (isTurkish) "Alındı" else "Owned"
    val maxedLabel: String get() = if (isTurkish) "Son Seviye" else "Maxed"

    val freeGemAdBtn: String get() = if (isTurkish) "+1 Elmas (Reklam)" else "+1 Gem (Ad)"
    val cloudSyncBtn: String get() = if (isTurkish) "Bulut Test" else "Cloud Test"

    val statusReady: String get() = if (isTurkish) "Tarlandan kafene taze başlangıç!" else "Fresh from your farm to your cafe!"

    fun coinsLabel(amount: Int): String = if (isTurkish) "Altın: $amount" else "Coins: $amount"
    fun gemsLabel(amount: Int): String = if (isTurkish) "Elmas: $amount" else "Gems: $amount"
    fun starLabel(level: Int, xp: Int, nextXp: Int): String =
        if (isTurkish) "Yıldız $level ($xp/$nextXp XP)" else "Star $level ($xp/$nextXp XP)"
    fun repLabel(rep: Int): String = if (isTurkish) "İtibar: $rep/100" else "Rep: $rep/100"
    fun storageLabel(used: Int, cap: Int): String = if (isTurkish) "Depo: $used/$cap" else "Storage: $used/$cap"
    fun tableTitle(idx: Int): String = if (isTurkish) "Masa ${idx + 1}" else "Table ${idx + 1}"
    fun levelUpBanner(star: Int): String =
        if (isTurkish) "Tebrikler! Yıldız $star oldun!" else "Level Up! You reached Star $star!"

    fun cropName(def: CropDef): String = if (isTurkish) def.nameTr else def.nameEn
    fun recipeName(def: RecipeDef): String = if (isTurkish) def.nameTr else def.nameEn
    fun charName(card: CharacterCard): String = if (isTurkish) card.nameTr else card.nameEn
    fun charPersonality(card: CharacterCard): String = if (isTurkish) card.personalityTr else card.personalityEn

    fun formatDuration(ms: Long): String {
        val totalSec = (ms / 1000L).coerceAtLeast(0L)
        val hours = totalSec / 3600
        val mins = (totalSec % 3600) / 60
        val secs = totalSec % 60
        return when {
            hours > 0 -> "${hours}h ${mins}m"
            mins > 0 -> "${mins}m ${secs}s"
            else -> "${secs}s"
        }
    }
}
