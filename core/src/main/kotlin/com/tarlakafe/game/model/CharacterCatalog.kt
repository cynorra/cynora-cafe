package com.tarlakafe.game.model

enum class CharacterId {
    SELIN,
    KEMAL_USTA,
    DEFNE,
    BORA,
    NINE_SUKRAN
}

data class CharacterCard(
    val id: CharacterId,
    val nameEn: String,
    val nameTr: String,
    val personalityEn: String,
    val personalityTr: String,
    val favoriteRecipes: List<RecipeId>,
    val templatesEn: List<String>,
    val templatesTr: List<String>
)

/**
 * First 5 persistent cafe regulars from Tab 1.pdf.
 * Daily lines use local templates filled with memory fields; AI is only invoked on milestone moments.
 */
object CharacterCatalog {
    val characters: List<CharacterCard> = listOf(
        CharacterCard(
            id = CharacterId.SELIN,
            nameEn = "Sophie",
            nameTr = "Selin",
            personalityEn = "Student in exam week, frazzled but warm",
            personalityTr = "Sınav haftasındaki öğrenci, telaşlı ama sıcak",
            favoriteRecipes = listOf(RecipeId.LATTE, RecipeId.MILKSHAKE),
            templatesEn = listOf(
                "Last time that {recipe} saved my study session!",
                "Running late for class, could I grab a {recipe}?"
            ),
            templatesTr = listOf(
                "Geçen seferki {recipe} sınav haftasında hayatımı kurtardı!",
                "Derse yetişiyorum, hızlıca bir {recipe} alabilir miyim?"
            )
        ),
        CharacterCard(
            id = CharacterId.KEMAL_USTA,
            nameEn = "Old Walt",
            nameTr = "Kemal Usta",
            personalityEn = "Retired gardener, few words, comments on your crops",
            personalityTr = "Emekli bahçıvan, az konuşur, tarlaya yorum yapar",
            favoriteRecipes = listOf(RecipeId.BLACK_COFFEE, RecipeId.TOMATO_SOUP),
            templatesEn = listOf(
                "Soil looks healthy today. One {recipe}, please.",
                "Good harvest. Same {recipe} as before."
            ),
            templatesTr = listOf(
                "Toprak bugün bereketli duruyor. Bir {recipe} alayım.",
                "Güzel hasat. Geçen seferki {recipe} iyiydi."
            )
        ),
        CharacterCard(
            id = CharacterId.DEFNE,
            nameEn = "Daisy",
            nameTr = "Defne",
            personalityEn = "Photographer, obsessed with the seasonal menu",
            personalityTr = "Fotoğrafçı, mevsim menüsüne meraklı",
            favoriteRecipes = listOf(RecipeId.STRAWBERRY_LEMONADE, RecipeId.STRAWBERRY_TART),
            templatesEn = listOf(
                "The lighting on your {recipe} is gorgeous today!",
                "Is there anything seasonal? Otherwise {recipe} is my favorite."
            ),
            templatesTr = listOf(
                "Bugünkü {recipe} tam fotoğraflık duruyor!",
                "Mevsim menüsünde ne var? Yoksa {recipe} her zaman favorim."
            )
        ),
        CharacterCard(
            id = CharacterId.BORA,
            nameEn = "Ben",
            nameTr = "Bora",
            personalityEn = "Courier in a hurry, keeps it short",
            personalityTr = "Kurye, acelesi var, kısa konuşur",
            favoriteRecipes = listOf(RecipeId.GRILLED_SANDWICH, RecipeId.BREAD),
            templatesEn = listOf(
                "Quick stop. One {recipe}.",
                "Back on route soon — {recipe} was great last time."
            ),
            templatesTr = listOf(
                "Hızlı uğradım. Bir {recipe}.",
                "Teslimat bekliyor — geçen seferki {recipe} şahaneydi."
            )
        ),
        CharacterCard(
            id = CharacterId.NINE_SUKRAN,
            nameEn = "Granny Rose",
            nameTr = "Nine Şükran",
            personalityEn = "Neighbor with a sweet tooth and advice for everyone",
            personalityTr = "Komşu teyze, tatlı sever, hep tavsiye verir",
            favoriteRecipes = listOf(RecipeId.OMELETTE, RecipeId.STRAWBERRY_TART),
            templatesEn = listOf(
                "Don't forget to rest, dear. I'd love a {recipe}.",
                "Your {recipe} reminds me of home."
            ),
            templatesTr = listOf(
                "Kendini çok yorma yavrum. Bir {recipe} alayım.",
                "Senin {recipe} ev yapımı gibi oluyor."
            )
        )
    )
}
