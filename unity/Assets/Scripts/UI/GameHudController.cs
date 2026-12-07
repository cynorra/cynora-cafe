using System.Collections;
using TarlaKafe.Core;
using TarlaKafe.Services;
using TarlaKafe.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TarlaKafe.UI
{
    /// <summary>
    /// HUD built from code: resources, XP, toast, seed/recipe tray, order cards,
    /// badges above the farm plots and floating rewards. Layout is 720 units wide.
    /// </summary>
    public class GameHudController : MonoBehaviour
    {
        private class OrderCard
        {
            public RectTransform Root;
            public RectTransform Avatar;
            public Image AvatarFill;
            public Text Initial, Name, Line;
            public Image Dish;
            public Image ServeFace, ServeEdge;
            public Text ServeText;
            public CustomerAgent Customer;
            public GameObject ServeRoot;
        }

        private class PlotBadge
        {
            public RectTransform Root;
            public Image Circle, Icon;
            public GameObject Timer;
            public Text TimerText;
        }

        private const float OrderTop = 108f, OrderStep = 136f, TrayBottom = 138f;

        private IsoCameraRig _rig;
        private CafeWorld _cafe;
        private AdMobBridge _adMob;
        private Camera _camera;
        private Canvas _canvas;
        private CanvasScaler _scaler;

        private RectTransform _safeArea, _badgeLayer, _tray, _fxLayer;
        private Text _coins, _gems, _star, _xp;
        private RectTransform _xpFill;
        private RectTransform _toast;
        private CanvasGroup _toastGroup;
        private Text _toastText;
        private Text _toggleLabel;
        private Image _toggleIcon;
        private float _toastAt = -10f;
        private float _recipeScroll;
        private ScrollRect _recipes;
        private int _shownCoins = -1;

        private readonly OrderCard[] _orders = new OrderCard[2];
        private PlotBadge[] _badges;

        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);

        public void Init(IsoCameraRig rig, CafeWorld cafe, AdMobBridge adMob)
        {
            _rig = rig;
            _cafe = cafe;
            _adMob = adMob;
            _camera = rig.GetComponent<Camera>();

            Build();

            var manager = GameManager.Instance;
            manager.OnStateChanged += Refresh;
            manager.OnStatusMessage += ShowToast;
            manager.OnStarLevelUp += OnStarUp;
            manager.OnCropHarvested += OnHarvest;
            manager.OnCustomerServed += OnServed;
            Refresh();
        }

        private void OnDestroy()
        {
            var manager = GameManager.Instance;
            if (manager == null) return;
            manager.OnStateChanged -= Refresh;
            manager.OnStatusMessage -= ShowToast;
            manager.OnStarLevelUp -= OnStarUp;
            manager.OnCropHarvested -= OnHarvest;
            manager.OnCustomerServed -= OnServed;
        }

        private static bool Turkish => GameManager.Instance.State.IsTurkish;
        private static string T(string tr, string en) => Turkish ? tr : en;

        // ---------- construction ----------

        private void Build()
        {
            if (EventSystem.current == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _scaler = gameObject.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.referenceResolution = new Vector2(720f, 1280f);
            gameObject.AddComponent<GraphicRaycaster>();
            MatchScreen();

            _badgeLayer = UiKit.Stretch(UiKit.Rect("Badges", transform));
            _safeArea = UiKit.Stretch(UiKit.Rect("SafeArea", transform));
            BuildTopBar();
            for (int i = 0; i < _orders.Length; i++) _orders[i] = BuildOrderCard(i);
            _tray = UiKit.Place(UiKit.Rect("Tray", _safeArea), BottomCenter, new Vector2(0f, TrayBottom), new Vector2(704f, 220f));
            BuildBottomButtons();
            BuildToast();
            _fxLayer = UiKit.Stretch(UiKit.Rect("Effects", transform));
        }

        /// <summary>Keeps at least 720x1280 units visible on both tall phones and wide tablets.</summary>
        private void MatchScreen()
        {
            _scaler.matchWidthOrHeight = Screen.width / (float)Screen.height < 720f / 1280f ? 0f : 1f;
        }

        private Text Pill(string name, float x, float width, string icon)
        {
            var root = UiKit.Place(UiKit.Rect(name, _safeArea), TopLeft, new Vector2(x, -24f), new Vector2(width, 62f));
            var face = UiKit.Card(root, UiKit.Cream, UiKit.Wood, 31f);
            UiKit.Icon(root, IconFactory.Get(icon), 74f, new Vector2(0f, 0.5f), new Vector2(-8f, 2f));
            var text = UiKit.Label(face, "", UiKit.Number, UiKit.Ink);
            UiKit.Stretch(text.rectTransform, 58f, 0f, 8f, 0f);
            return UiKit.Fit(text, 20);
        }

        private void BuildTopBar()
        {
            _coins = Pill("Coins", 20f, 192f, "coin");
            _gems = Pill("Gems", 236f, 150f, "gem");

            var level = UiKit.Place(UiKit.Rect("Level", _safeArea), TopLeft, new Vector2(414f, -24f), new Vector2(292f, 62f));
            var face = UiKit.Card(level, UiKit.Cream, UiKit.Wood, 31f);

            var track = UiKit.Box(face, "Track", UiKit.Hex(0x6E4A30), 17f);
            UiKit.Stretch(track.rectTransform, 62f, 10f, 12f, 10f);
            var fill = UiKit.Box(track.transform, "Fill", UiKit.Leaf, 14f);
            _xpFill = fill.rectTransform;
            _xpFill.anchorMin = Vector2.zero;
            _xpFill.anchorMax = new Vector2(0f, 1f);
            _xpFill.offsetMin = new Vector2(3f, 3f);
            _xpFill.offsetMax = new Vector2(3f, -3f);
            _xp = UiKit.Outlined(UiKit.Label(track.transform, "", UiKit.Caption, Color.white), UiKit.Ink, 2f);

            var star = UiKit.Icon(level, IconFactory.Get("star"), 86f, new Vector2(0f, 0.5f), new Vector2(-10f, 3f));
            _star = UiKit.Outlined(UiKit.Label(star.transform, "", UiKit.Title, Color.white), UiKit.Hex(0x9A4A08), 2.2f);
            UiKit.Stretch(_star.rectTransform, 0f, 0f, 0f, 6f);
        }

        private void BuildToast()
        {
            _toast = UiKit.Place(UiKit.Rect("Toast", _safeArea), BottomCenter, new Vector2(0f, 0f), new Vector2(400f, 58f));
            _toastGroup = _toast.gameObject.AddComponent<CanvasGroup>();
            _toastGroup.alpha = 0f;
            _toastGroup.blocksRaycasts = false;
            var back = UiKit.Box(_toast, "Back", new Color(0.23f, 0.12f, 0.06f, 0.9f), 29f);
            UiKit.Stretch(back.rectTransform);
            _toastText = UiKit.Label(_toast, "", 28, UiKit.Cream);
        }

        private void BuildBottomButtons()
        {
            var toggle = UiKit.Place(UiKit.Rect("Toggle", _safeArea), Vector2.zero, new Vector2(14f, 18f), new Vector2(468f, 104f));
            var face = UiKit.Button(toggle, UiKit.Honey, 34f, ToggleWorld);
            _toggleIcon = UiKit.Icon(face, IconFactory.Get("home"), 74f, new Vector2(0f, 0.5f), new Vector2(24f, 0f));
            _toggleLabel = UiKit.Outlined(UiKit.Label(face, "", UiKit.Big, Color.white), UiKit.Hex(0x8A4B00), 3f);
            UiKit.Stretch(_toggleLabel.rectTransform, 96f, 0f, 20f, 0f);

            var ad = UiKit.Place(UiKit.Rect("Reward", _safeArea), new Vector2(1f, 0f), new Vector2(-14f, 18f), new Vector2(208f, 104f));
            var adFace = UiKit.Button(ad, UiKit.Grape, 34f, WatchAd);
            UiKit.Icon(adFace, IconFactory.Get("play"), 40f, new Vector2(0f, 0.5f), new Vector2(24f, 0f));
            var plus = UiKit.Outlined(UiKit.Label(adFace, "+1", UiKit.Big, Color.white), UiKit.Hex(0x4A2A82), 3f);
            UiKit.Stretch(plus.rectTransform, 62f, 0f, 70f, 0f);
            UiKit.Icon(adFace, IconFactory.Get("gem"), 58f, new Vector2(1f, 0.5f), new Vector2(-14f, 0f));
        }

        private OrderCard BuildOrderCard(int index)
        {
            var card = new OrderCard();
            card.Root = UiKit.Place(UiKit.Rect("Order" + index, _safeArea), TopCenter,
                new Vector2(0f, -OrderTop - index * OrderStep), new Vector2(696f, 128f));
            var face = UiKit.Card(card.Root, UiKit.Cream, UiKit.Wood, 30f, 5f);

            var hit = card.Root.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            card.Root.gameObject.AddComponent<Button>().onClick.AddListener(() => Serve(card));

            card.Avatar = UiKit.Place(UiKit.Rect("Avatar", face), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(92f, 92f));
            var ring = UiKit.Box(card.Avatar, "Ring", UiKit.Ink, 48f);
            UiKit.Stretch(ring.rectTransform);
            card.AvatarFill = UiKit.Box(card.Avatar, "Fill", Color.white, 43f);
            UiKit.Stretch(card.AvatarFill.rectTransform, 5f, 5f, 5f, 5f);
            card.Initial = UiKit.Outlined(UiKit.Label(card.Avatar, "", 52, Color.white), UiKit.Ink);

            card.Name = UiKit.Label(face, "", UiKit.Title, UiKit.Wood, null, TextAnchor.UpperLeft);
            UiKit.Stretch(card.Name.rectTransform, 118f, 0f, 168f, 0f);
            card.Line = UiKit.Label(face, "", UiKit.BodySize, UiKit.Ink, UiKit.Body, TextAnchor.UpperLeft);
            UiKit.Stretch(card.Line.rectTransform, 118f, 4f, 168f, 44f);
            UiKit.Fit(card.Line, 18);

            var serve = UiKit.Place(UiKit.Rect("Serve", face), new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(150f, 108f));
            var serveFace = UiKit.Button(serve, UiKit.Leaf, 26f, () => Serve(card));
            card.ServeRoot = serve.gameObject;
            card.ServeEdge = serve.Find("Edge").GetComponent<Image>();
            card.ServeFace = serveFace.GetComponent<Image>();
            card.Dish = UiKit.Icon(serveFace, null, 60f, new Vector2(0.5f, 1f), new Vector2(0f, -1f));
            card.ServeText = UiKit.Outlined(UiKit.Label(serveFace, "", 26, Color.white), UiKit.Ink, 2.2f);
            UiKit.Stretch(card.ServeText.rectTransform, 4f, 0f, 4f, 58f);
            UiKit.Fit(card.ServeText, 18);

            card.Root.gameObject.SetActive(false);
            return card;
        }

        // ---------- state ----------

        public void Refresh()
        {
            var state = GameManager.Instance.State;
            int floor = EconomyCatalog.XpThresholdForStar(state.StarLevel);
            int next = EconomyCatalog.XpThresholdForStar(state.StarLevel + 1);

            _coins.text = state.Coins.ToString();
            _gems.text = state.Gems.ToString();
            _star.text = state.StarLevel.ToString();
            _xp.text = $"{state.Xp} / {next} XP";
            float progress = Mathf.Clamp01((state.Xp - floor) / (float)Mathf.Max(1, next - floor));
            _xpFill.anchorMax = new Vector2(progress, 1f);
            _xpFill.gameObject.SetActive(progress > 0.001f);
            if (_shownCoins >= 0 && state.Coins != _shownCoins) StartCoroutine(Punch(_coins.rectTransform));
            _shownCoins = state.Coins;

            _toggleLabel.text = _rig.ViewingCafe ? T("Tarlaya Git", "Go to Farm") : T("Kafeye Git", "Go to Cafe");
            _toggleIcon.sprite = IconFactory.Get(_rig.ViewingCafe ? "sprout" : "home");
            RebuildTray();
        }

        private void RebuildTray()
        {
            if (_recipes != null) _recipeScroll = _recipes.content.anchoredPosition.x;
            _recipes = null;
            foreach (Transform child in _tray)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }

            bool cafe = _rig.ViewingCafe;
            _tray.sizeDelta = new Vector2(704f, cafe ? 262f : 212f);

            var back = UiKit.Stretch(UiKit.Rect("Back", _tray));
            UiKit.Card(back, UiKit.Paper, UiKit.Wood, 34f, 6f);

            var ribbon = UiKit.Place(UiKit.Rect("Ribbon", _tray), TopCenter, new Vector2(0f, 24f), new Vector2(250f, 50f));
            var ribbonFace = UiKit.Card(ribbon, UiKit.Wood, UiKit.Ink, 22f);
            UiKit.Outlined(UiKit.Label(ribbonFace, cafe ? T("Mutfak", "Kitchen") : T("Tohum Seç", "Pick a Seed"), UiKit.Title, UiKit.Cream),
                UiKit.Ink, 1.8f);

            if (cafe) BuildRecipes();
            else BuildSeeds();
        }

        private void BuildSeeds()
        {
            var manager = GameManager.Instance;
            const float width = 106f, gap = 8f;
            float start = -(EconomyCatalog.Crops.Count - 1) * (width + gap) / 2f;

            for (int i = 0; i < EconomyCatalog.Crops.Count; i++)
            {
                var crop = EconomyCatalog.Crops[i];
                var id = crop.Id;
                bool locked = crop.UnlockStar > manager.State.StarLevel;
                bool selected = !locked && manager.SelectedSeed == id;

                var root = UiKit.Place(UiKit.Rect(crop.NameEn, _tray), BottomCenter,
                    new Vector2(start + i * (width + gap), selected ? 22f : 14f), new Vector2(width, 160f));
                var face = UiKit.Button(root, locked ? UiKit.Locked : selected ? UiKit.Honey : UiKit.Cream, 22f, () =>
                {
                    if (locked)
                    {
                        ShowToast(UnlockMessage(crop.UnlockStar));
                        return;
                    }
                    manager.SelectedSeed = id;
                    RebuildTray();
                });

                var icon = UiKit.Icon(face, IconFactory.Crop(id), 72f, TopCenter, new Vector2(0f, -6f));
                if (locked) icon.color = new Color(0.45f, 0.4f, 0.35f, 0.55f);

                var name = UiKit.Label(face, Turkish ? crop.NameTr : crop.NameEn, UiKit.Caption, UiKit.Ink);
                UiKit.Stretch(name.rectTransform, 3f, 36f, 3f, 78f);
                UiKit.Fit(name, 16);

                if (locked)
                {
                    UiKit.Icon(face, IconFactory.Get("lock"), 46f, TopCenter, new Vector2(0f, -20f));
                    Price(face, "star", crop.UnlockStar.ToString());
                }
                else
                {
                    if (crop.SeedCostCoins > 0) Price(face, "coin", crop.SeedCostCoins.ToString());
                    else Price(face, null, T("Bedava", "Free"));
                    Badge(root, manager.GetCropCount(id));
                }
            }
        }

        private static void Price(RectTransform face, string icon, string value)
        {
            var chip = UiKit.Box(face, "Price", new Color(0.29f, 0.17f, 0.1f, 0.14f), 15f);
            UiKit.Place(chip.rectTransform, BottomCenter, new Vector2(0f, 7f), new Vector2(88f, 30f));
            var text = UiKit.Label(chip.transform, value, UiKit.Caption, UiKit.Ink);
            if (icon == null) return;
            UiKit.Icon(chip.transform, IconFactory.Get(icon), 28f, new Vector2(0f, 0.5f), new Vector2(8f, 0f));
            UiKit.Stretch(text.rectTransform, 30f, 0f, 6f, 0f);
        }

        /// <summary>Stock counter hanging on the top right corner of a card.</summary>
        private static void Badge(RectTransform root, int count)
        {
            if (count <= 0) return;
            var badge = UiKit.Box(root, "Count", UiKit.Ink, 20f);
            UiKit.Place(badge.rectTransform, Vector2.one, new Vector2(6f, 8f), new Vector2(count > 99 ? 58f : 42f, 40f));
            var fill = UiKit.Box(badge.transform, "Fill", UiKit.Berry, 17f);
            UiKit.Stretch(fill.rectTransform, 3f, 3f, 3f, 3f);
            UiKit.Label(badge.transform, count.ToString(), UiKit.Caption, Color.white);
        }

        private void BuildRecipes()
        {
            var manager = GameManager.Instance;
            int star = manager.State.StarLevel;
            const float width = 164f, gap = 10f;

            var view = UiKit.Stretch(UiKit.Rect("Recipes", _tray), 10f, 8f, 10f, 20f);
            view.gameObject.AddComponent<RectMask2D>();
            var catcher = view.gameObject.AddComponent<Image>();
            catcher.color = Color.clear;
            var content = UiKit.Rect("Content", view);
            content.anchorMin = Vector2.zero;
            content.anchorMax = new Vector2(0f, 1f);
            content.pivot = new Vector2(0f, 0.5f);
            _recipes = view.gameObject.AddComponent<ScrollRect>();
            _recipes.content = content;
            _recipes.vertical = false;
            _recipes.movementType = ScrollRect.MovementType.Clamped;

            // Cookable-now recipes first, locked ones at the end.
            var sorted = EconomyCatalog.Recipes.FindAll(r => EconomyCatalog.IsRecipeAvailable(r.Id, star));
            sorted.AddRange(EconomyCatalog.Recipes.FindAll(r => !EconomyCatalog.IsRecipeAvailable(r.Id, star)));

            content.sizeDelta = new Vector2(sorted.Count * (width + gap) + gap, 0f);
            content.anchoredPosition = new Vector2(Mathf.Min(0f, _recipeScroll), 0f);

            for (int i = 0; i < sorted.Count; i++)
            {
                var recipe = sorted[i];
                var id = recipe.Id;
                bool locked = !EconomyCatalog.IsRecipeAvailable(id, star);
                bool ready = !locked && HasIngredients(recipe);

                var root = UiKit.Place(UiKit.Rect(recipe.NameEn, content), Vector2.zero,
                    new Vector2(gap + i * (width + gap), 6f), new Vector2(width, 212f));
                var face = UiKit.Button(root, locked ? UiKit.Locked : ready ? UiKit.Hex(0xCDEB9E) : UiKit.Cream, 22f, () =>
                {
                    if (locked) ShowToast(UnlockMessage(RequiredStar(recipe)));
                    else Cook(id);
                });

                var icon = UiKit.Icon(face, IconFactory.Recipe(id), 90f, TopCenter, new Vector2(0f, -4f));
                if (locked) icon.color = new Color(0.45f, 0.4f, 0.35f, 0.55f);

                var name = UiKit.Label(face, Turkish ? recipe.NameTr : recipe.NameEn, UiKit.Caption, UiKit.Ink);
                UiKit.Stretch(name.rectTransform, 5f, 48f, 5f, 94f);
                UiKit.Fit(name, 17);

                if (locked)
                {
                    UiKit.Icon(face, IconFactory.Get("lock"), 52f, TopCenter, new Vector2(0f, -24f));
                    Price(face, "star", RequiredStar(recipe).ToString());
                    continue;
                }
                Ingredients(face, recipe);
                Badge(root, manager.GetRecipeCount(id));
            }
        }

        private static int RequiredStar(RecipeDef recipe)
        {
            int star = recipe.UnlockStar;
            foreach (var kv in recipe.CropIngredients) star = Mathf.Max(star, EconomyCatalog.GetCrop(kv.Key).UnlockStar);
            return star;
        }

        private static bool HasIngredients(RecipeDef recipe)
        {
            var manager = GameManager.Instance;
            foreach (var kv in recipe.CropIngredients)
                if (manager.GetCropCount(kv.Key) < kv.Value) return false;
            foreach (var kv in recipe.RecipeIngredients)
                if (manager.GetRecipeCount(kv.Key) < kv.Value) return false;
            return true;
        }

        /// <summary>Row of "icon + needed amount" chips; red amounts are what is still missing.</summary>
        private static void Ingredients(RectTransform face, RecipeDef recipe)
        {
            var manager = GameManager.Instance;
            int count = recipe.CropIngredients.Count + recipe.RecipeIngredients.Count;
            float width = count > 2 ? 50f : 64f;
            float x = -(count - 1) * width / 2f;

            void Chip(Sprite sprite, int need, int have)
            {
                var chip = UiKit.Box(face, "Need", new Color(0.29f, 0.17f, 0.1f, 0.14f), 16f);
                UiKit.Place(chip.rectTransform, BottomCenter, new Vector2(x, 7f), new Vector2(width - 3f, 38f));
                UiKit.Icon(chip.transform, sprite, count > 2 ? 28f : 34f, new Vector2(0f, 0.5f), new Vector2(1f, 0f));
                var text = UiKit.Label(chip.transform, need.ToString(), UiKit.BodySize,
                    have >= need ? UiKit.Hex(0x2E7D1E) : UiKit.Hex(0xC62F22));
                UiKit.Stretch(text.rectTransform, count > 2 ? 27f : 33f, 0f, 2f, 0f);
                x += width;
            }

            foreach (var kv in recipe.CropIngredients) Chip(IconFactory.Crop(kv.Key), kv.Value, manager.GetCropCount(kv.Key));
            foreach (var kv in recipe.RecipeIngredients) Chip(IconFactory.Recipe(kv.Key), kv.Value, manager.GetRecipeCount(kv.Key));
        }

        private static string UnlockMessage(int star) => T($"Yıldız {star} seviyesinde açılır", $"Unlocks at Star {star}");

        // ---------- actions ----------

        private void Serve(OrderCard card)
        {
            if (card.Customer != null) card.Customer.OnTapped();
        }

        private void Cook(RecipeId id)
        {
            if (!GameManager.Instance.CookRecipe(id))
                ShowToast(T("Malzeme yetmiyor", "Not enough ingredients"));
        }

        private void ToggleWorld()
        {
            _rig.ViewingCafe = !_rig.ViewingCafe;
            Refresh();
        }

        private void WatchAd()
        {
            _adMob.ShowRewardedAd(
                onRewardEarned: () =>
                {
                    GameManager.Instance.AddGems(1);
                    ShowToast(T("+1 Elmas!", "+1 Gem!"));
                },
                onUnavailable: reason => ShowToast(T("Reklam şu an yok", "No ad available")));
        }

        private void OnStarUp(int star)
        {
            ShowToast(T($"Yıldız {star}!", $"Star {star}!"));
            Float(new Vector2(Screen.width * 0.5f, Screen.height * 0.6f), "star", T($"Seviye {star}!", $"Level {star}!"), 1.4f);
        }

        private void OnHarvest(int plotIndex, CropId crop)
        {
            foreach (var plot in FarmPlot.All)
            {
                if (plot.Index != plotIndex) continue;
                Float(_camera.WorldToScreenPoint(plot.transform.position + Vector3.up), crop.ToString(),
                    "+" + EconomyCatalog.GetCrop(crop).YieldPerHarvest, 1f);
            }
        }

        private void OnServed(CharacterId character, int total, int tip)
        {
            foreach (var customer in _cafe.Seats)
            {
                if (customer == null || customer.Character != character) continue;
                Float(_camera.WorldToScreenPoint(customer.BubbleAnchor), "coin", "+" + total, 1.2f);
            }
        }

        private void ShowToast(string message)
        {
            _toastText.text = message;
            _toast.sizeDelta = new Vector2(Mathf.Min(690f, _toastText.preferredWidth + 56f), 58f);
            _toastAt = Time.time;
        }

        private void Float(Vector2 screenPosition, string icon, string value, float scale)
        {
            var root = UiKit.Place(UiKit.Rect("Float", _fxLayer), Center, Vector2.zero, new Vector2(240f, 80f));
            root.position = screenPosition;
            root.localScale = Vector3.one * scale;
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            UiKit.Icon(root, IconFactory.Get(icon), 70f, new Vector2(0f, 0.5f), new Vector2(10f, 0f));
            var text = UiKit.Outlined(UiKit.Label(root, value, UiKit.Big, Color.white, null, TextAnchor.MiddleLeft), UiKit.Ink, 3f);
            UiKit.Stretch(text.rectTransform, 88f);
            StartCoroutine(Rise(root, group));
        }

        private IEnumerator Rise(RectTransform root, CanvasGroup group)
        {
            for (float t = 0f; t < 1.1f; t += Time.deltaTime)
            {
                root.anchoredPosition += Vector2.up * (110f * Time.deltaTime);
                group.alpha = Mathf.Clamp01((1.1f - t) * 3f);
                yield return null;
            }
            Destroy(root.gameObject);
        }

        private static IEnumerator Punch(RectTransform rect)
        {
            for (float t = 0f; t < 0.25f; t += Time.deltaTime)
            {
                rect.localScale = Vector3.one * (1f + Mathf.Sin(t / 0.25f * Mathf.PI) * 0.22f);
                yield return null;
            }
            rect.localScale = Vector3.one;
        }

        // ---------- per frame ----------

        private void LateUpdate()
        {
            if (_safeArea == null) return;
            MatchScreen();
            var area = Screen.safeArea;
            _safeArea.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            _safeArea.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);

            float age = Time.time - _toastAt;
            _toastGroup.alpha = age > 2.6f ? 0f : Mathf.Clamp01((2.6f - age) * 3f);
            _toast.localScale = Vector3.one * (1f + 0.18f * Mathf.Clamp01(1f - age / 0.16f));

            UpdateOrders();
            UpdateBadges();
            Frame(area);
        }

        private void Frame(Rect safe)
        {
            float scale = _canvas.scaleFactor;
            // Reserve room for both cards in the cafe so the view does not jump as customers come and go.
            float top = _rig.ViewingCafe ? OrderTop + OrderStep * _orders.Length - 10f : 96f;
            float tray = TrayBottom + _tray.sizeDelta.y + 24f;
            _rig.TopInset = Screen.height - safe.yMax + top * scale;
            _rig.BottomInset = safe.yMin + tray * scale;
            _toast.anchoredPosition = new Vector2(0f, tray + 14f);
        }

        private void UpdateOrders()
        {
            var manager = GameManager.Instance;
            int slot = 0;
            for (int i = 0; i < _orders.Length; i++)
            {
                var card = _orders[i];
                var customer = i < _cafe.Seats.Count ? _cafe.Seats[i] : null;
                card.Customer = customer;
                bool visible = _rig.ViewingCafe && customer != null && customer.Line.Length > 0;
                card.Root.gameObject.SetActive(visible);
                if (!visible) continue;

                // Visible cards stack without leaving a hole for an empty seat.
                card.Root.anchoredPosition = new Vector2(0f, -OrderTop - slot++ * OrderStep);

                var person = CharacterCatalog.Get(customer.Character);
                string name = Turkish ? person.NameTr : person.NameEn;
                card.Name.text = name;
                card.Initial.text = name.Substring(0, 1);
                card.AvatarFill.color = person.AccentColor;
                card.Line.text = customer.Line;
                card.ServeRoot.SetActive(customer.Waiting);
                card.Dish.sprite = IconFactory.Recipe(customer.Order);

                bool stocked = manager.GetRecipeCount(customer.Order) > 0;
                var color = stocked ? UiKit.Leaf : UiKit.Hex(0xB6A48C);
                card.ServeFace.color = color;
                card.ServeEdge.color = UiKit.Shade(color, 0.52f);
                card.ServeText.text = stocked ? T("Servis Et", "Serve") : T("Önce Pişir", "Cook First");
            }
        }

        private void UpdateBadges()
        {
            var plots = FarmPlot.All;
            if (_badges == null || _badges.Length != plots.Count)
            {
                foreach (Transform child in _badgeLayer) Destroy(child.gameObject);
                _badges = new PlotBadge[plots.Count];
            }

            long now = GameManager.NowMs;
            for (int i = 0; i < plots.Count; i++)
            {
                var plot = plots[i];
                if (_badges[i] == null) _badges[i] = BuildBadge(plot);
                var badge = _badges[i];
                var data = plot.Data;
                bool visible = !_rig.ViewingCafe && data != null && data.IsPlanted;
                badge.Root.gameObject.SetActive(visible);
                if (!visible) continue;

                bool ready = data.IsReady(now);
                float bob = ready ? Mathf.Sin(Time.time * 4f + i) * 0.12f : 0f;
                badge.Root.position = (Vector2)_camera.WorldToScreenPoint(plot.transform.position + Vector3.up * (1.45f + bob));

                bool thirsty = !ready && !data.Watered;
                badge.Circle.gameObject.SetActive(ready || thirsty);
                badge.Icon.sprite = ready ? IconFactory.Crop(data.Crop) : IconFactory.Get("water");
                badge.Circle.color = ready ? UiKit.Hex(0xA6E36C) : UiKit.Cream;
                badge.Timer.SetActive(!ready);
                if (!ready) badge.TimerText.text = Clock(data.RemainingMs(now));
            }
        }

        private PlotBadge BuildBadge(FarmPlot plot)
        {
            var badge = new PlotBadge();
            badge.Root = UiKit.Place(UiKit.Rect("Badge", _badgeLayer), Center, Vector2.zero, new Vector2(120f, 130f));

            badge.Circle = UiKit.Box(badge.Root, "Bubble", UiKit.Cream, 40f);
            UiKit.Place(badge.Circle.rectTransform, TopCenter, Vector2.zero, new Vector2(80f, 80f));
            badge.Circle.raycastTarget = true;
            badge.Circle.gameObject.AddComponent<Button>().onClick.AddListener(plot.OnTapped);
            var outline = badge.Circle.gameObject.AddComponent<Outline>();
            outline.effectColor = UiKit.Ink;
            outline.effectDistance = new Vector2(2.5f, -2.5f);
            badge.Icon = UiKit.Icon(badge.Circle.transform, null, 62f, Center, Vector2.zero);

            var timer = UiKit.Box(badge.Root, "Timer", new Color(0.23f, 0.12f, 0.06f, 0.85f), 18f);
            UiKit.Place(timer.rectTransform, BottomCenter, new Vector2(0f, 10f), new Vector2(104f, 36f));
            badge.Timer = timer.gameObject;
            badge.TimerText = UiKit.Label(timer.transform, "", UiKit.Caption, UiKit.Cream);
            return badge;
        }

        private static string Clock(long ms)
        {
            long s = (ms + 999) / 1000;
            return s >= 3600 ? $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}" : $"{s / 60}:{s % 60:00}";
        }
    }
}
