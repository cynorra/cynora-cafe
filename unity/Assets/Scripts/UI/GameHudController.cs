using TarlaKafe.Core;
using TarlaKafe.Services;
using TarlaKafe.World;
using UnityEngine;
using UnityEngine.UI;

namespace TarlaKafe.UI
{
    /// <summary>
    /// Minimal floating HUD so 85% of the screen remains the live 2D Farm & Cafe world.
    /// </summary>
    public class GameHudController : MonoBehaviour
    {
        public Text HudStatsText;
        public Text StatusToastText;
        public Text ToggleWorldButtonLabel;
        public CafeWorldController WorldController;
        public AdMobBridge AdMob;

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged += Refresh;
                GameManager.Instance.OnStatusMessage += ShowToast;
            }
            Refresh();
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= Refresh;
                GameManager.Instance.OnStatusMessage -= ShowToast;
            }
        }

        public void Refresh()
        {
            if (GameManager.Instance == null || GameManager.Instance.State == null) return;
            var st = GameManager.Instance.State;
            int nextXp = EconomyCatalog.XpThresholdForStar(st.StarLevel + 1);
            int wheat = GameManager.Instance.GetCropCount(CropId.Wheat);
            int bread = GameManager.Instance.GetRecipeCount(RecipeId.Bread);

            if (HudStatsText != null)
            {
                HudStatsText.text = st.IsTurkish
                    ? $"Altın: {st.Coins}  |  Elmas: {st.Gems}  |  Yıldız {st.StarLevel} ({st.Xp}/{nextXp} XP)\nİtibar: {st.Reputation}/100  |  Buğday: {wheat}  |  Ekmek: {bread}"
                    : $"Coins: {st.Coins}  |  Gems: {st.Gems}  |  Star {st.StarLevel} ({st.Xp}/{nextXp} XP)\nRep: {st.Reputation}/100  |  Wheat: {wheat}  |  Bread: {bread}";
            }

            if (ToggleWorldButtonLabel != null && WorldController != null)
            {
                ToggleWorldButtonLabel.text = WorldController.IsViewingCafe
                    ? (st.IsTurkish ? "Tarlaya Git" : "Go to Farm")
                    : (st.IsTurkish ? "Kafeye Git" : "Go to Cafe");
            }
        }

        public void OnClickToggleWorld()
        {
            if (WorldController == null) return;
            WorldController.ToggleWorld();
            Refresh();
        }

        public void OnClickQuickCookBread()
        {
            if (GameManager.Instance == null) return;
            if (!GameManager.Instance.CookRecipe(RecipeId.Bread))
            {
                ShowToast(GameManager.Instance.State.IsTurkish ? "Ekmek için 2 Buğday gerek!" : "Need 2 Wheat to bake Bread!");
            }
        }

        public void OnClickRewardedGemAd()
        {
            if (AdMob == null)
            {
                GameManager.Instance?.AddGems(1);
                ShowToast("+1 Gem (Editor Preview)");
                return;
            }
            AdMob.ShowRewardedAd(
                onRewardEarned: () =>
                {
                    GameManager.Instance?.AddGems(1);
                    ShowToast("+1 Gem!");
                },
                onUnavailable: reason => ShowToast($"AdMob: {reason}")
            );
        }

        private void ShowToast(string message)
        {
            if (StatusToastText != null) StatusToastText.text = message;
        }
    }
}
