using System;
using System.Collections;
using TarlaKafe.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TarlaKafe.UI
{
    /// <summary>Pop-up windows (shop, settings, book, menu, speed up, welcome back) and the tutorial banner.</summary>
    public partial class GameHudController
    {
        private RectTransform _dialogLayer;
        private GameObject _dialog;
        private Action _rebuildDialog;
        private bool _shopShowsCafe;
        private Action _onClose;

        private RectTransform _tutorial;
        private Text _tutorialText;

        // ---------- frame ----------

        /// <summary>Dimmed backdrop with a titled card. Returns the card's content area.</summary>
        private RectTransform Dialog(string title, float height, Action rebuild)
        {
            // Rebuilding the same window must not count as closing it.
            if (_dialog != null)
            {
                if (_rebuildDialog == null || rebuild == null) RunOnClose();
                _dialog.SetActive(false);
                Destroy(_dialog);
            }
            _rebuildDialog = rebuild;

            var root = UiKit.Stretch(UiKit.Rect("Dialog", _dialogLayer));
            _dialog = root.gameObject;
            var dim = UiKit.Stretch(UiKit.Rect("Dim", root), -100f, -200f, -100f, -200f);
            dim.gameObject.AddComponent<Image>().color = new Color(0.14f, 0.07f, 0.02f, 0.62f);

            var window = UiKit.Place(UiKit.Rect("Window", root), Center, new Vector2(0f, -20f), new Vector2(672f, height));
            var face = UiKit.Card(window, UiKit.Paper, UiKit.Wood, 40f, 7f);

            var ribbon = UiKit.Place(UiKit.Rect("Title", window), TopCenter, new Vector2(0f, 34f), new Vector2(420f, 72f));
            var ribbonFace = UiKit.Card(ribbon, UiKit.Wood, UiKit.Ink, 30f);
            var text = UiKit.Outlined(UiKit.Label(ribbonFace, title, 36, UiKit.Cream), UiKit.Ink, 2f);
            UiKit.Fit(text, 24);

            var close = UiKit.Place(UiKit.Rect("Close", window), Vector2.one, new Vector2(14f, 24f), new Vector2(66f, 68f));
            var closeFace = UiKit.Button(close, UiKit.Berry, 30f, CloseDialog);
            UiKit.Outlined(UiKit.Label(closeFace, "×", 44, Color.white), UiKit.Ink, 2f);

            var body = UiKit.Rect("Body", face);
            UiKit.Stretch(body, 14f, 14f, 14f, 48f);
            return body;
        }

        private void CloseDialog()
        {
            if (_dialog == null) return;
            _dialog.SetActive(false);
            Destroy(_dialog);
            _dialog = null;
            _rebuildDialog = null;
            RunOnClose();
        }

        private void RunOnClose()
        {
            var action = _onClose;
            _onClose = null;
            action?.Invoke();
        }

        private void RefreshDialog() => _rebuildDialog?.Invoke();

        private static RectTransform Row(RectTransform body, float y, float height, Color color)
        {
            var row = UiKit.Place(UiKit.Rect("Row", body), TopCenter, new Vector2(0f, -y), new Vector2(630f, height));
            var back = UiKit.Box(row, "Back", color, 24f);
            UiKit.Stretch(back.rectTransform);
            return row;
        }

        private static Text Words(RectTransform parent, string content, int size, Color color, float left, float bottom, float right,
            float top, Font font = null, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var text = UiKit.Label(parent, content, size, color, font, align);
            UiKit.Stretch(text.rectTransform, left, bottom, right, top);
            return UiKit.Fit(text, 15);
        }

        private static void ActionButton(RectTransform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color, string label,
            string icon, Action onClick)
        {
            var root = UiKit.Place(UiKit.Rect("Action", parent), anchor, position, size);
            var face = UiKit.Button(root, color, 24f, onClick);
            var text = UiKit.Outlined(UiKit.Label(face, label, 28, Color.white), UiKit.Ink, 2.2f);
            UiKit.Stretch(text.rectTransform, icon == null ? 8f : 52f, 0f, 8f, 0f);
            UiKit.Fit(text, 18);
            if (icon != null) UiKit.Icon(face, IconFactory.Get(icon), 42f, new Vector2(0f, 0.5f), new Vector2(10f, 0f));
        }

        // ---------- shop ----------

        private static string UpgradeIcon(UpgradeId id)
        {
            switch (id)
            {
                case UpgradeId.FarmPlot: return "sprout";
                case UpgradeId.WateringCan: return "water";
                case UpgradeId.StorageExpansion: return "box";
                case UpgradeId.CafeTable: return "table";
                case UpgradeId.DecorHerbShelf: return "pot";
                case UpgradeId.DecorFairyLights: return "bulb";
                case UpgradeId.DecorWindowBench: return "bench";
                default: return "RBlackCoffee";
            }
        }

        private void OpenShop()
        {
            _shopShowsCafe = _rig.ViewingCafe;
            ShowShop();
        }

        private void ShowShop()
        {
            var manager = GameManager.Instance;
            var state = manager.State;
            var list = Upgrades.All(state).FindAll(u => u.Farm != _shopShowsCafe);
            var body = Dialog(T("Yatırım", "Upgrades"), 150f + list.Count * 112f, ShowShop);

            for (int tab = 0; tab < 2; tab++)
            {
                bool cafe = tab == 1;
                ActionButton(body, TopCenter, new Vector2(cafe ? 158f : -158f, -4f), new Vector2(306f, 72f),
                    cafe == _shopShowsCafe ? UiKit.Honey : UiKit.Hex(0xB6A48C), cafe ? T("Kafe", "Cafe") : T("Tarla", "Farm"),
                    cafe ? "home" : "sprout", () =>
                    {
                        _shopShowsCafe = cafe;
                        ShowShop();
                    });
            }

            for (int i = 0; i < list.Count; i++)
            {
                var upgrade = list[i];
                var id = upgrade.Id;
                var row = Row(body, 88f + i * 112f, 106f, UiKit.Cream);
                UiKit.Icon(row, IconFactory.Get(UpgradeIcon(id)), 76f, new Vector2(0f, 0.5f), new Vector2(14f, 0f));
                string name = Turkish ? upgrade.NameTr : upgrade.NameEn;
                if (upgrade.MaxLevel > 1) name += $"  <size=20><color=#8A6A52>{upgrade.Level}/{upgrade.MaxLevel}</color></size>";
                Words(row, name, 30, UiKit.Ink, 102f, 44f, 190f, 6f);
                Words(row, Turkish ? upgrade.DescTr : upgrade.DescEn, 21, UiKit.InkSoft, 102f, 8f, 190f, 58f, UiKit.Body);

                var spot = new Vector2(1f, 0.5f);
                var size = new Vector2(168f, 82f);
                var at = new Vector2(-12f, 0f);
                if (upgrade.Maxed)
                    ActionButton(row, spot, at, size, UiKit.Hex(0xB6A48C), upgrade.MaxLevel > 1 ? T("Son Seviye", "Maxed") : T("Alındı", "Owned"), null, null);
                else if (state.StarLevel < upgrade.MinStar)
                    ActionButton(row, spot, at, size, UiKit.Hex(0xB6A48C), T($"Yıldız {upgrade.MinStar}", $"Star {upgrade.MinStar}"), "lock",
                        () => ShowToast(UnlockMessage(upgrade.MinStar)));
                else
                    ActionButton(row, spot, at, size, state.Coins >= upgrade.Cost ? UiKit.Leaf : UiKit.Hex(0xB6A48C), upgrade.Cost.ToString(), "coin",
                        () => manager.Purchase(id));
            }
        }

        // ---------- settings ----------

        private const string AppPrivacyPolicyUrl = "https://cynorra.github.io/cozy-farm/privacy-policy.html";
        private const string DataDeletionUrl = "https://cynorra.github.io/cozy-farm/delete-account.html";

        private void OpenSettings() => ShowSettings();

        private void ShowSettings()
        {
            var manager = GameManager.Instance;
            var state = manager.State;
            var body = Dialog(T("Ayarlar", "Settings"), 700f, ShowSettings);

            var language = Row(body, 8f, 100f, UiKit.Cream);
            Words(language, T("Dil", "Language"), 32, UiKit.Ink, 24f, 0f, 340f, 0f);
            ActionButton(language, new Vector2(1f, 0.5f), new Vector2(-170f, 0f), new Vector2(150f, 72f),
                state.IsTurkish ? UiKit.Honey : UiKit.Hex(0xB6A48C), "Türkçe", null, () => SetLanguage(true));
            ActionButton(language, new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(150f, 72f),
                state.IsTurkish ? UiKit.Hex(0xB6A48C) : UiKit.Honey, "English", null, () => SetLanguage(false));

            var sound = Row(body, 120f, 100f, UiKit.Cream);
            Words(sound, T("Ses efektleri", "Sound effects"), 32, UiKit.Ink, 24f, 0f, 200f, 0f);
            ActionButton(sound, new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(150f, 72f),
                state.SoundOn ? UiKit.Leaf : UiKit.Hex(0xB6A48C), state.SoundOn ? T("Açık", "On") : T("Kapalı", "Off"), null,
                () => manager.SetSound(!state.SoundOn));

            ActionButton(body, TopCenter, new Vector2(0f, -236f), new Vector2(630f, 88f), UiKit.Sky,
                T("Kafemi Paylaş", "Share My Cafe"), "share", ShareCafe);
            ActionButton(body, TopCenter, new Vector2(0f, -336f), new Vector2(630f, 88f), UiKit.Grape,
                T("Gizlilik", "Privacy"), null, ShowPrivacy);
            ActionButton(body, TopCenter, new Vector2(0f, -436f), new Vector2(630f, 88f), UiKit.Berry,
                T("Verileri Sil", "Delete Data"), null, ShowResetConfirm);

            var about = Row(body, 540f, 64f, Color.clear);
            Words(about, $"Berry Acre {Application.version}", 22, UiKit.InkSoft, 0f, 0f, 0f, 0f, UiKit.Body, TextAnchor.MiddleCenter);
        }

        private void SetLanguage(bool turkish) => GameManager.Instance.SetLanguage(turkish);

        private void ShowResetConfirm()
        {
            var body = Dialog(T("Verileri Sil", "Delete Data"), 470f, ShowResetConfirm);
            var row = Row(body, 8f, 240f, UiKit.Cream);
            Words(row, T(
                    "Bu cihazdaki tüm oyun verilerin (altın, elmas, tarla, tarifler ve müşteri anıları) kalıcı olarak silinecek ve oyun baştan başlayacak.\n\n" +
                    "Bu işlem geri alınamaz.",
                    "All game data on this device (coins, gems, farm, recipes, and customer memories) will be permanently deleted and the game will restart.\n\n" +
                    "This action cannot be undone."),
                24, UiKit.Ink, 22f, 16f, 22f, 16f, UiKit.Body, TextAnchor.MiddleLeft);

            ActionButton(body, TopCenter, new Vector2(-158f, -270f), new Vector2(306f, 88f), UiKit.Hex(0xB6A48C),
                T("Vazgeç", "Cancel"), null, ShowSettings);
            ActionButton(body, TopCenter, new Vector2(158f, -270f), new Vector2(306f, 88f), UiKit.Berry,
                T("Evet, Sil", "Yes, Delete"), null, () =>
                {
                    CloseDialog();
                    GameManager.Instance.ResetProgress();
                });
        }

        private void ShowPrivacy()
        {
            bool hasConsentOptions = _adMob != null && _adMob.CanChangePrivacyOptions;
            var body = Dialog(T("Gizlilik", "Privacy"), hasConsentOptions ? 908f : 816f, ShowPrivacy);
            var row = Row(body, 8f, 440f, UiKit.Cream);
            Words(row, T(
                    "Oyun ilerlemen yalnızca bu cihazda saklanır. Oyun hesap açmanı istemez ve senden isim, e-posta gibi bilgi toplamaz.\n\n" +
                    "Ayarlar > Verileri Sil üzerinden cihazdaki tüm oyun verilerini istediğin zaman kalıcı olarak silebilirsin.\n\n" +
                    "Ödüllü reklamlar Google AdMob ile gösterilir. AdMob, reklam sunmak için cihaz kimliği gibi verileri Google'ın gizlilik politikasına göre işleyebilir.",
                    "Your progress is stored only on this device. The game needs no account and does not ask for your name or e-mail.\n\n" +
                    "You can permanently delete all local game data anytime via Settings > Delete Data.\n\n" +
                    "Rewarded ads are served by Google AdMob, which may process data such as the advertising ID under Google's privacy policy."),
                23, UiKit.Ink, 22f, 16f, 22f, 16f, UiKit.Body, TextAnchor.UpperLeft);

            ActionButton(body, TopCenter, new Vector2(0f, -464f), new Vector2(630f, 78f), UiKit.Grape,
                T("Uygulama Gizlilik Politikası", "App Privacy Policy"), null,
                () => Application.OpenURL(AppPrivacyPolicyUrl));
            ActionButton(body, TopCenter, new Vector2(0f, -554f), new Vector2(630f, 78f), UiKit.Sky,
                T("Google Gizlilik Politikası", "Google Privacy Policy"), null,
                () => Application.OpenURL("https://policies.google.com/privacy"));
            ActionButton(body, TopCenter, new Vector2(0f, -644f), new Vector2(630f, 78f), UiKit.Berry,
                T("Veri Silme Bilgisi", "Data Deletion Info"), null,
                () => Application.OpenURL(DataDeletionUrl));

            if (hasConsentOptions)
            {
                ActionButton(body, TopCenter, new Vector2(0f, -734f), new Vector2(630f, 78f), UiKit.Leaf,
                    T("Reklam Tercihleri", "Ad Preferences"), null,
                    () => _adMob.ShowPrivacyOptions(err =>
                    {
                        if (!string.IsNullOrEmpty(err))
                            ShowToast(T("Reklam tercihleri açılamadı.", "Could not open ad preferences."));
                    }));
            }
        }

        // ---------- customer book and menu ----------

        private void OpenBook() => ShowBook();

        private void ShowBook()
        {
            var manager = GameManager.Instance;
            var body = Dialog(T("Müşteri Defteri", "Regulars"), 150f + CharacterCatalog.Characters.Count * 128f, ShowBook);
            var summary = Row(body, 0f, 56f, Color.clear);
            Words(summary, T($"İtibar {manager.State.Reputation}/100  •  Servis {manager.State.TotalOrdersServed}",
                    $"Reputation {manager.State.Reputation}/100  •  Served {manager.State.TotalOrdersServed}"),
                26, UiKit.Wood, 0f, 0f, 0f, 0f, null, TextAnchor.MiddleCenter);

            for (int i = 0; i < CharacterCatalog.Characters.Count; i++)
            {
                var person = CharacterCatalog.Characters[i];
                var memory = manager.State.Memories.Find(m => m.Character == person.Id);
                bool met = memory != null && memory.Visits > 0;
                var row = Row(body, 62f + i * 128f, 120f, UiKit.Cream);

                var avatar = UiKit.Box(row, "Avatar", met ? person.AccentColor : UiKit.Locked, 38f);
                UiKit.Place(avatar.rectTransform, new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(76f, 76f));
                string name = Turkish ? person.NameTr : person.NameEn;
                UiKit.Outlined(UiKit.Label(avatar.transform, name.Substring(0, 1), 40, Color.white), UiKit.Ink, 2f);

                string title = met
                    ? $"{name}  <size=20><color=#8A6A52>{T("Yakınlık", "Bond")} {memory.RelationshipLevel} • {memory.Visits} {T("ziyaret", "visits")}</color></size>"
                    : name;
                Words(row, title, 28, UiKit.Ink, 104f, 68f, 10f, 4f);
                string desc = Turkish ? person.PersonalityTr : person.PersonalityEn;
                if (met && person.FavoriteRecipes != null && person.FavoriteRecipes.Count > 0)
                {
                    var favs = new System.Collections.Generic.List<string>();
                    foreach (var rid in person.FavoriteRecipes)
                    {
                        var r = EconomyCatalog.GetRecipe(rid);
                        if (r != null) favs.Add(Turkish ? r.NameTr : r.NameEn);
                    }
                    desc += "  •  " + T("Favori: ", "Fav: ") + string.Join(", ", favs);
                }
                Words(row, desc, 20, UiKit.InkSoft, 104f, 38f, 10f, 48f, UiKit.Body);
                string memoryLine = T("Henüz servis yapmadın.", "Not served yet.");
                if (met)
                {
                    if (memory.LastOrders.Count > 0 && Enum.TryParse(memory.LastOrders[memory.LastOrders.Count - 1], out RecipeId lastRecipeId))
                    {
                        var lastRecipe = EconomyCatalog.GetRecipe(lastRecipeId);
                        memoryLine = T($"{memory.Visits}. ziyaretinde {lastRecipe.NameTr} çok beğendi.",
                            $"Loved the {lastRecipe.NameEn} on visit #{memory.Visits}.");
                    }
                    else
                    {
                        memoryLine = memory.OneLineMemory;
                    }
                }
                Words(row, memoryLine, 20, UiKit.Wood, 104f, 6f, 10f, 80f, UiKit.Body);
            }
        }

        private void OpenMenu() => ShowMenu();

        private void ShowMenu()
        {
            var manager = GameManager.Instance;
            var recipes = EconomyCatalog.Recipes.FindAll(r => EconomyCatalog.IsRecipeAvailable(r.Id, manager.State.StarLevel));
            var body = Dialog(T("Bugünün Menüsü", "Today's Menu"), 200f + Mathf.Ceil(recipes.Count / 2f) * 104f, ShowMenu);
            var hint = Row(body, 0f, 90f, Color.clear);
            Words(hint, T($"Menüdeki tarifler %10 fazla kazandırır ve daha çok istenir. {manager.State.ActiveMenu.Count}/{manager.State.MenuSlots} dolu.",
                    $"Dishes on the menu earn 10% more and are ordered more. {manager.State.ActiveMenu.Count}/{manager.State.MenuSlots} used."),
                22, UiKit.Wood, 10f, 0f, 10f, 0f, UiKit.Body, TextAnchor.MiddleCenter);

            for (int i = 0; i < recipes.Count; i++)
            {
                var recipe = recipes[i];
                var id = recipe.Id;
                bool on = manager.OnMenu(id);
                var root = UiKit.Place(UiKit.Rect("Dish", body), TopCenter,
                    new Vector2(i % 2 == 0 ? -158f : 158f, -96f - i / 2 * 104f), new Vector2(308f, 96f));
                var face = UiKit.Button(root, on ? UiKit.Honey : UiKit.Cream, 24f, () => manager.ToggleMenu(id));
                UiKit.Icon(face, IconFactory.Recipe(id), 66f, new Vector2(0f, 0.5f), new Vector2(10f, 0f));
                string label = Turkish ? recipe.NameTr : recipe.NameEn;
                if (GameManager.IsSeasonal(id, GameManager.NowMs)) label += T("\n<size=18>Mevsim +%20</size>", "\n<size=18>Seasonal +20%</size>");
                Words((RectTransform)face, label, 24, UiKit.Ink, 82f, 0f, 8f, 0f);
            }
        }

        // ---------- daily quests ----------

        private void OpenQuests() => ShowQuests();

        private void ShowQuests()
        {
            var manager = GameManager.Instance;
            var quests = manager.GetDailyQuests();
            var body = Dialog(T("Günlük Görevler", "Daily Quests"), 140f + quests.Count * 124f, ShowQuests);

            for (int i = 0; i < quests.Count; i++)
            {
                var q = quests[i];
                int index = q.Index;
                var row = Row(body, 8f + i * 124f, 114f, UiKit.Cream);

                string icon = index == 0 ? "sprout" : index == 1 ? "home" : "star";
                UiKit.Icon(row, IconFactory.Get(icon), 72f, new Vector2(0f, 0.5f), new Vector2(14f, 0f));

                int shown = Mathf.Min(q.Progress, q.Target);
                string title = $"{(Turkish ? q.TitleTr : q.TitleEn)}  <size=22><color=#8A6A52>{shown}/{q.Target}</color></size>";
                Words(row, title, 28, UiKit.Ink, 98f, 52f, 186f, 8f);
                Words(row, T($"Ödül: +{q.RewardCoins} altın, +{q.RewardGems} elmas", $"Reward: +{q.RewardCoins} coins, +{q.RewardGems} gems"),
                    21, UiKit.Wood, 98f, 8f, 186f, 60f, UiKit.Body);

                var spot = new Vector2(1f, 0.5f);
                var size = new Vector2(166f, 82f);
                var at = new Vector2(-12f, 0f);
                if (q.Claimed)
                    ActionButton(row, spot, at, size, UiKit.Hex(0xB6A48C), T("Alındı", "Claimed"), null, null);
                else if (q.Ready)
                    ActionButton(row, spot, at, size, UiKit.Leaf, T("Al", "Claim"), "gem", () => manager.ClaimDailyQuest(index));
                else
                    ActionButton(row, spot, at, size, UiKit.Hex(0xB6A48C), $"{shown}/{q.Target}", null, null);
            }
        }

        // ---------- speed up, welcome back, share ----------

        private void OpenSpeedUp(int plotIndex)
        {
            var manager = GameManager.Instance;
            if (plotIndex < 0 || plotIndex >= manager.State.FarmPlots.Count) return;
            var plot = manager.State.FarmPlots[plotIndex];
            var body = Dialog(T("Hemen Olsun mu?", "Finish Now?"), 360f, null);
            UiKit.Icon(body, IconFactory.Crop(plot.Crop), 130f, TopCenter, new Vector2(0f, -10f));
            var row = Row(body, 150f, 50f, Color.clear);
            Words(row, T($"Kalan süre {Clock(plot.RemainingMs(GameManager.NowMs))}", $"Time left {Clock(plot.RemainingMs(GameManager.NowMs))}"),
                28, UiKit.Ink, 0f, 0f, 0f, 0f, null, TextAnchor.MiddleCenter);
            ActionButton(body, TopCenter, new Vector2(-158f, -212f), new Vector2(306f, 88f), UiKit.Grape, T("1 Elmas", "1 Gem"), "gem", () =>
            {
                if (manager.FinishPlot(plotIndex, true)) CloseDialog();
            });
            ActionButton(body, TopCenter, new Vector2(158f, -212f), new Vector2(306f, 88f), UiKit.Sky, T("Reklam İzle", "Watch Ad"), "play", () =>
            {
                RewardedAd(() => manager.FinishPlot(plotIndex, false));
                CloseDialog();
            });
        }

        private void OpenOffline()
        {
            var manager = GameManager.Instance;
            if (manager.PendingOffline == null) return;
            var earned = manager.PendingOffline.Value;
            var visitor = CharacterCatalog.Get(earned.Visitor);
            var body = Dialog(T("Tekrar Hoş Geldin!", "Welcome Back!"), 460f, null);
            UiKit.Icon(body, IconFactory.Get("coin"), 130f, TopCenter, new Vector2(0f, -8f));
            var amount = Row(body, 140f, 70f, Color.clear);
            Words(amount, "+" + earned.Coins, 56, UiKit.Wood, 0f, 0f, 0f, 0f, null, TextAnchor.MiddleCenter);
            var story = Row(body, 214f, 90f, UiKit.Cream);
            Words(story, T($"Sen yokken {earned.Customers} müşteri geldi. {visitor.NameTr} de uğradı!",
                    $"{earned.Customers} customers came while you were away. {visitor.NameEn} stopped by!"),
                24, UiKit.Ink, 16f, 4f, 16f, 4f, UiKit.Body, TextAnchor.MiddleCenter);
            ActionButton(body, TopCenter, new Vector2(-158f, -318f), new Vector2(306f, 88f), UiKit.Leaf, T("Al", "Collect"), "coin", () =>
            {
                manager.ClaimOffline(false);
                CloseDialog();
            });
            ActionButton(body, TopCenter, new Vector2(158f, -318f), new Vector2(306f, 88f), UiKit.Grape, T("2 Katı", "Double"), "play", () =>
            {
                RewardedAd(() =>
                {
                    manager.ClaimOffline(true);
                    CloseDialog();
                });
            });
            // Closing the window with the cross or the back button still pays the single amount.
            _onClose = () =>
            {
                if (!_adMob.Busy) manager.ClaimOffline(false);
            };
        }

        private void ShareCafe()
        {
            CloseDialog();
            if (!_rig.ViewingCafe) ToggleWorld();
            StartCoroutine(CaptureAndShare());
        }

        private IEnumerator CaptureAndShare()
        {
            yield return new WaitForSeconds(1f); // let the camera arrive
            _canvas.enabled = false;
            yield return new WaitForEndOfFrame();
            var picture = ScreenCapture.CaptureScreenshotAsTexture();
            _canvas.enabled = true;
            bool shared = Services.ShareService.Share(picture.EncodeToPNG(), T("Kafeme bir bak!", "Look at my cafe!"));
            Destroy(picture);
            if (!shared) ShowToast(T("Bu cihazda paylaşım desteklenmiyor", "Sharing is not supported on this device"));
        }

        // ---------- tutorial ----------

        private void BuildTutorial()
        {
            _tutorial = UiKit.Place(UiKit.Rect("Tutorial", _safeArea), BottomCenter, Vector2.zero, new Vector2(696f, 82f));
            var face = UiKit.Card(_tutorial, UiKit.Hex(0xFFE9B0), UiKit.Ink, 28f);
            _tutorialText = Words((RectTransform)face, "", 25, UiKit.Ink, 22f, 4f, 130f, 4f);
            ActionButton((RectTransform)face, new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(112f, 58f), UiKit.Hex(0xB6A48C), "", null,
                () => GameManager.Instance.SkipTutorial());
            _skipLabel = face.Find("Action/Face/Text").GetComponent<Text>();
        }

        private Text _skipLabel;

        private void UpdateTutorial()
        {
            var manager = GameManager.Instance;
            int step = manager.State.TutorialStep;
            bool visible = step < GameManager.TutorialSteps && _dialog == null;
            _tutorial.gameObject.SetActive(visible);
            if (!visible) return;

            _skipLabel.text = T("Geç", "Skip");
            switch (step)
            {
                case 0:
                    _tutorialText.text = T("1/4 Hazır buğdaya dokunup hasat et.", "1/4 Tap the ripe wheat to harvest it.");
                    break;
                case 1:
                    _tutorialText.text = _rig.ViewingCafe
                        ? T("2/4 Mutfaktan Ekmek pişir.", "2/4 Cook Bread in the kitchen.")
                        : T("2/4 Kafeye geç ve bir şey pişir.", "2/4 Go to the cafe and cook something.");
                    break;
                case 2:
                    _tutorialText.text = T("3/4 Müşterinin istediğini pişirip servis et.", "3/4 Cook what a customer wants and serve it.");
                    break;
                default:
                    _tutorialText.text = T("4/4 Yatırım'dan bir şey satın al.", "4/4 Buy something from Upgrade.");
                    break;
            }
        }
    }
}
