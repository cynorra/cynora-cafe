using System.Collections.Generic;
using UnityEngine;

namespace TarlaKafe.Core
{
    public enum CharacterId
    {
        Selin,
        KemalUsta,
        Defne,
        Bora,
        NineSukran
    }

    public class CharacterCard
    {
        public CharacterId Id;
        public string NameEn;
        public string NameTr;
        public string PersonalityEn;
        public string PersonalityTr;
        public Color AccentColor;
        public List<RecipeId> FavoriteRecipes;
        public string[] TemplatesEn;
        public string[] TemplatesTr;
    }

    public static class CharacterCatalog
    {
        public static readonly List<CharacterCard> Characters = new List<CharacterCard>
        {
            new CharacterCard
            {
                Id = CharacterId.Selin,
                NameEn = "Sophie",
                NameTr = "Selin",
                PersonalityEn = "Student in exam week, frazzled but warm",
                PersonalityTr = "Sınav haftasındaki öğrenci, telaşlı ama sıcak",
                AccentColor = new Color(0.65f, 0.55f, 0.88f),
                FavoriteRecipes = new List<RecipeId> { RecipeId.Latte, RecipeId.Milkshake },
                TemplatesEn = new[] { "Last time that {recipe} saved my study session!", "Running late for class, could I grab a {recipe}?" },
                TemplatesTr = new[] { "Geçen seferki {recipe} sınav haftasında hayatımı kurtardı!", "Derse yetişiyorum, hızlıca bir {recipe} alabilir miyim?" }
            },
            new CharacterCard
            {
                Id = CharacterId.KemalUsta,
                NameEn = "Old Walt",
                NameTr = "Kemal Usta",
                PersonalityEn = "Retired gardener, few words, comments on your crops",
                PersonalityTr = "Emekli bahçıvan, az konuşur, tarlaya yorum yapar",
                AccentColor = new Color(0.54f, 0.76f, 0.47f),
                FavoriteRecipes = new List<RecipeId> { RecipeId.BlackCoffee, RecipeId.TomatoSoup },
                TemplatesEn = new[] { "Soil looks healthy today. One {recipe}, please.", "Good harvest. Same {recipe} as before." },
                TemplatesTr = new[] { "Toprak bugün bereketli duruyor. Bir {recipe} alayım.", "Güzel hasat. Geçen seferki {recipe} iyiydi." }
            },
            new CharacterCard
            {
                Id = CharacterId.Defne,
                NameEn = "Daisy",
                NameTr = "Defne",
                PersonalityEn = "Photographer, obsessed with the seasonal menu",
                PersonalityTr = "Fotoğrafçı, mevsim menüsüne meraklı",
                AccentColor = new Color(0.95f, 0.55f, 0.66f),
                FavoriteRecipes = new List<RecipeId> { RecipeId.StrawberryLemonade, RecipeId.StrawberryTart },
                TemplatesEn = new[] { "The lighting on your {recipe} is gorgeous today!", "Is there anything seasonal? Otherwise {recipe} is my favorite." },
                TemplatesTr = new[] { "Bugünkü {recipe} tam fotoğraflık duruyor!", "Mevsim menüsünde ne var? Yoksa {recipe} her zaman favorim." }
            },
            new CharacterCard
            {
                Id = CharacterId.Bora,
                NameEn = "Ben",
                NameTr = "Bora",
                PersonalityEn = "Courier in a hurry, keeps it short",
                PersonalityTr = "Kurye, acelesi var, kısa konuşur",
                AccentColor = new Color(0.56f, 0.78f, 0.91f),
                FavoriteRecipes = new List<RecipeId> { RecipeId.GrilledSandwich, RecipeId.Bread },
                TemplatesEn = new[] { "Quick stop. One {recipe}.", "Back on route soon — {recipe} was great last time." },
                TemplatesTr = new[] { "Hızlı uğradım. Bir {recipe}.", "Teslimat bekliyor — geçen seferki {recipe} şahaneydi." }
            },
            new CharacterCard
            {
                Id = CharacterId.NineSukran,
                NameEn = "Granny Rose",
                NameTr = "Nine Şükran",
                PersonalityEn = "Neighbor with a sweet tooth and advice for everyone",
                PersonalityTr = "Komşu teyze, tatlı sever, hep tavsiye verir",
                AccentColor = new Color(0.94f, 0.77f, 0.40f),
                FavoriteRecipes = new List<RecipeId> { RecipeId.Omelette, RecipeId.StrawberryTart },
                TemplatesEn = new[] { "Don't forget to rest, dear. I'd love a {recipe}.", "Your {recipe} reminds me of home." },
                TemplatesTr = new[] { "Kendini çok yorma yavrum. Bir {recipe} alayım.", "Senin {recipe} ev yapımı gibi oluyor." }
            }
        };

        public static CharacterCard Get(CharacterId id) => Characters.Find(c => c.Id == id);
    }
}
