package com.tarlakafe.game.i18n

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

    val testAdButton: String get() = if (isTurkish) "Ödüllü Reklam Testi" else "Test Rewarded Ad"
    val testFirebaseButton: String get() = if (isTurkish) "Firebase Testi" else "Test Firebase"
    val harvestWheatButton: String get() = if (isTurkish) "+2 Buğday Hasat Et" else "Harvest +2 Wheat"
    val statusReady: String get() = if (isTurkish) "Kapı 1 hazır: libGDX + Android çalışıyor" else "Gate 1 ready: libGDX + Android running"

    fun coinsLabel(amount: Int): String = if (isTurkish) "Altın: $amount" else "Coins: $amount"
    fun gemsLabel(amount: Int): String = if (isTurkish) "Elmas: $amount" else "Gems: $amount"
    fun starLabel(level: Int): String = if (isTurkish) "Yıldız: $level" else "Star: $level"
    fun repLabel(rep: Int): String = if (isTurkish) "İtibar: $rep/100" else "Reputation: $rep/100"
}
