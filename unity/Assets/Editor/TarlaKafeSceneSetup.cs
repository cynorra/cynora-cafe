#if UNITY_EDITOR
using TarlaKafe.Core;
using TarlaKafe.Services;
using TarlaKafe.UI;
using TarlaKafe.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TarlaKafe.EditorTools
{
    /// <summary>
    /// One-click Unity Editor scene builder:
    /// Menu: Tarla & Kafe -> Create 2D Farm & Cafe Scene
    /// Builds a complete playable 2D FarmVille + Cozy Cafe scene with backgrounds, 4 interactive plots,
    /// animated walking customers, speech bubbles, and floating HUD.
    /// </summary>
    public static class TarlaKafeSceneSetup
    {
        [MenuItem("Tarla & Kafe/Create 2D Farm & Cafe Scene")]
        public static void CreateCompleteScene()
        {
            EnsureTextureImportedAsSprite("Assets/Art/farm_background.jpg");
            EnsureTextureImportedAsSprite("Assets/Art/cafe_interior.jpg");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Main Camera (Orthographic 2D Portrait)
            var camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            var cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.backgroundColor = new Color(0.98f, 0.95f, 0.91f);
            camObj.transform.position = new Vector3(0f, 0f, -10f);
            camObj.AddComponent<AudioListener>();

            // 2. Core Managers
            var managers = new GameObject("GameManagers");
            managers.AddComponent<GameManager>();
            var adMob = managers.AddComponent<AdMobBridge>();
            managers.AddComponent<FirebaseBridge>();

            // 3. Farm World (centered at X = 0)
            var farmRoot = new GameObject("FarmWorld");
            CreateBackgroundSprite("FarmBackground", "Assets/Art/farm_background.jpg", farmRoot.transform, new Vector3(0f, 0f, 5f), -10);

            Sprite whiteSquare = CreateFallbackSquareSprite();
            Vector2[] plotPositions =
            {
                new Vector2(-1.15f, -0.3f),
                new Vector2(1.15f, -0.3f),
                new Vector2(-1.15f, -1.85f),
                new Vector2(1.15f, -1.85f)
            };

            for (int i = 0; i < plotPositions.Length; i++)
            {
                var plotObj = new GameObject($"FarmPlot_{i + 1}");
                plotObj.transform.SetParent(farmRoot.transform);
                plotObj.transform.position = new Vector3(plotPositions[i].x, plotPositions[i].y, 0f);
                plotObj.transform.localScale = new Vector3(1.85f, 1.15f, 1f);

                var col = plotObj.AddComponent<BoxCollider2D>();
                col.size = Vector2.one;

                var soilSr = plotObj.AddComponent<SpriteRenderer>();
                soilSr.sprite = whiteSquare;
                soilSr.color = new Color(0.58f, 0.41f, 0.28f);
                soilSr.sortingOrder = 1;

                var glowObj = new GameObject("ReadyGlow");
                glowObj.transform.SetParent(plotObj.transform, false);
                glowObj.transform.localScale = new Vector3(1.12f, 1.15f, 1f);
                var glowSr = glowObj.AddComponent<SpriteRenderer>();
                glowSr.sprite = whiteSquare;
                glowSr.sortingOrder = 0;
                glowSr.enabled = false;

                var cropObj = new GameObject("CropVisual");
                cropObj.transform.SetParent(plotObj.transform, false);
                cropObj.transform.localPosition = new Vector3(0f, 0.22f, 0f);
                cropObj.transform.localScale = new Vector3(0.45f, 0.65f, 1f);
                var cropSr = cropObj.AddComponent<SpriteRenderer>();
                cropSr.sprite = whiteSquare;
                cropSr.sortingOrder = 3;
                cropSr.enabled = false;

                var plotComp = plotObj.AddComponent<FarmPlot2D>();
                plotComp.PlotIndex = i;
                plotComp.SoilRenderer = soilSr;
                plotComp.CropRenderer = cropSr;
                plotComp.ReadyGlowRenderer = glowSr;
            }

            // 4. Cafe World (centered at X = 14 for smooth camera pan)
            var cafeRoot = new GameObject("CafeWorld");
            cafeRoot.transform.position = new Vector3(14f, 0f, 0f);
            CreateBackgroundSprite("CafeBackground", "Assets/Art/cafe_interior.jpg", cafeRoot.transform, new Vector3(14f, 0f, 5f), -10);

            var doorPoint = new GameObject("CafeDoor").transform;
            doorPoint.SetParent(cafeRoot.transform);
            doorPoint.position = new Vector3(14f, -4.4f, 0f);

            var seat1 = new GameObject("TableSeat_1").transform;
            seat1.SetParent(cafeRoot.transform);
            seat1.position = new Vector3(12.6f, -0.8f, 0f);

            var seat2 = new GameObject("TableSeat_2").transform;
            seat2.SetParent(cafeRoot.transform);
            seat2.position = new Vector3(15.4f, -0.8f, 0f);

            var customerTemplate = CreateCustomerTemplate(cafeRoot.transform, whiteSquare);

            var cafeCtrl = cafeRoot.AddComponent<CafeWorldController>();
            cafeCtrl.CameraRig = camObj.transform;
            cafeCtrl.CafeDoorPoint = doorPoint;
            cafeCtrl.TableSeatPoints = new[] { seat1, seat2 };
            cafeCtrl.CustomerTemplate = customerTemplate;

            // 5. Floating HUD Canvas + EventSystem
            CreateFloatingHud(cafeCtrl, adMob);

            System.IO.Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/MainGame.unity");
            Debug.Log("Tarla & Kafe 2D Farm & Cafe Scene created at Assets/Scenes/MainGame.unity! Press Play to test.");
        }

        private static CustomerAgent2D CreateCustomerTemplate(Transform parent, Sprite square)
        {
            var obj = new GameObject("CustomerTemplate");
            obj.transform.SetParent(parent);
            var col = obj.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.2f, 1.4f);

            var sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.sortingOrder = 5;
            obj.transform.localScale = new Vector3(0.9f, 1.15f, 1f);

            // World-space speech bubble above customer head
            var bubbleCanvasObj = new GameObject("SpeechBubbleCanvas");
            bubbleCanvasObj.transform.SetParent(obj.transform, false);
            bubbleCanvasObj.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            bubbleCanvasObj.transform.localScale = Vector3.one * 0.01f;

            var canvas = bubbleCanvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 10;

            var bgObj = new GameObject("BubbleBg");
            bgObj.transform.SetParent(bubbleCanvasObj.transform, false);
            var bgImg = bgObj.AddComponent<Image>();
            bgImg.color = new Color(1f, 0.99f, 0.97f, 0.95f);
            var bgRt = bgObj.GetComponent<RectTransform>();
            bgRt.sizeDelta = new Vector2(260f, 96f);

            var textObj = new GameObject("BubbleText");
            textObj.transform.SetParent(bgObj.transform, false);
            var txt = textObj.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = 18;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = new Color(0.24f, 0.16f, 0.12f);
            var txtRt = textObj.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(8f, 6f);
            txtRt.offsetMax = new Vector2(-8f, -6f);

            var agent = obj.AddComponent<CustomerAgent2D>();
            agent.BodyRenderer = sr;
            agent.SpeechBubbleRoot = bubbleCanvasObj;
            agent.SpeechBubbleText = txt;
            obj.SetActive(false);
            return agent;
        }

        private static void CreateFloatingHud(CafeWorldController worldCtrl, AdMobBridge adMob)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();

            var canvasObj = new GameObject("FloatingHUD");
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(720f, 1280f);
            canvasObj.AddComponent<GraphicRaycaster>();

            var hud = canvasObj.AddComponent<GameHudController>();
            hud.WorldController = worldCtrl;
            hud.AdMob = adMob;

            // Top stats pill
            var topBar = CreateUiPanel(canvasObj.transform, "TopStatsBar", new Color(0.95f, 0.89f, 0.81f, 0.92f),
                new Vector2(0.04f, 0.89f), new Vector2(0.96f, 0.98f));
            hud.HudStatsText = CreateUiText(topBar.transform, "StatsText", "Tarla & Kafe", 24, new Color(0.24f, 0.16f, 0.12f));

            // Status toast
            var toastPanel = CreateUiPanel(canvasObj.transform, "ToastBar", new Color(1f, 1f, 1f, 0f),
                new Vector2(0.05f, 0.83f), new Vector2(0.95f, 0.88f));
            hud.StatusToastText = CreateUiText(toastPanel.transform, "ToastText", "Parsellere dokunarak ek ve hasat et!", 22, new Color(0.24f, 0.45f, 0.22f));

            // Bottom 3-button dock
            var dock = CreateUiPanel(canvasObj.transform, "BottomDock", new Color(0.95f, 0.89f, 0.81f, 0.92f),
                new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.10f));

            var toggleBtn = CreateUiButton(dock.transform, "ToggleWorldBtn", "Kafeye Git", new Color(0.94f, 0.77f, 0.40f),
                new Vector2(0.02f, 0.12f), new Vector2(0.35f, 0.88f));
            toggleBtn.onClick.AddListener(hud.OnClickToggleWorld);
            hud.ToggleWorldButtonLabel = toggleBtn.GetComponentInChildren<Text>();

            var cookBtn = CreateUiButton(dock.transform, "QuickCookBtn", "Ekmek Pişir", new Color(0.54f, 0.76f, 0.47f),
                new Vector2(0.37f, 0.12f), new Vector2(0.68f, 0.88f));
            cookBtn.onClick.AddListener(hud.OnClickQuickCookBread);

            var adBtn = CreateUiButton(dock.transform, "AdGemBtn", "+1 Elmas", new Color(0.65f, 0.55f, 0.88f),
                new Vector2(0.70f, 0.12f), new Vector2(0.98f, 0.88f));
            adBtn.onClick.AddListener(hud.OnClickRewardedGemAd);
        }

        private static GameObject CreateUiPanel(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        private static Text CreateUiText(Transform parent, string name, string content, int size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var txt = go.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.text = content;
            txt.fontSize = size;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return txt;
        }

        private static Button CreateUiButton(Transform parent, string name, string label, Color color, Vector2 min, Vector2 max)
        {
            var panel = CreateUiPanel(parent, name, color, min, max);
            var btn = panel.AddComponent<Button>();
            CreateUiText(panel.transform, "Label", label, 22, new Color(0.24f, 0.16f, 0.12f));
            return btn;
        }

        private static void EnsureTextureImportedAsSprite(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.SaveAndReimport();
            }
        }

        private static void CreateBackgroundSprite(string name, string assetPath, Transform parent, Vector3 pos, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            sr.sortingOrder = sortingOrder;
            go.transform.localScale = new Vector3(0.62f, 0.62f, 1f);
        }

        private static Sprite CreateFallbackSquareSprite()
        {
            var tex = new Texture2D(2, 2);
            tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
        }
    }
}
#endif
