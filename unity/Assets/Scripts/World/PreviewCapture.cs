#if UNITY_STANDALONE || UNITY_EDITOR
using System.Collections;
using System.IO;
using TarlaKafe.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TarlaKafe.World
{
    /// <summary>
    /// Desktop-only layout check: run the player with "-previewShots folder" and it saves farm and
    /// cafe screenshots, then quits. Never compiled into the Android build.
    /// </summary>
    public class PreviewCapture : MonoBehaviour
    {
        private string _folder;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-previewShots");
            if (i < 0 || i + 1 >= args.Length) return;
            new GameObject("PreviewCapture").AddComponent<PreviewCapture>()._folder = args[i + 1];
        }

        private IEnumerator Start()
        {
            Directory.CreateDirectory(_folder);
            yield return new WaitForSeconds(2f);
            yield return Shot("1_start.png");

            // Every look at once: ready, growing, empty and locked plots.
            var manager = GameManager.Instance;
            var state = manager.State;
            state.StarLevel = 4;
            state.Xp = 450;
            state.Coins = 5000;
            Click("Shop");
            yield return new WaitForSeconds(0.3f);
            yield return Shot("2_shop.png");
            Click("Close");
            manager.Purchase(UpgradeId.FarmPlot);
            var crops = new[] { CropId.Wheat, CropId.Tomato, CropId.Strawberry, CropId.Egg, CropId.Milk };
            for (int i = 0; i < state.FarmPlots.Count; i++)
            {
                manager.PlantPlot(i, crops[i % crops.Length]);
                var plot = state.FarmPlots[i];
                plot.IsPlanted = i != 3;
                plot.Crop = crops[i % crops.Length];
                plot.DurationMs = 600000;
                plot.PlantedAtUnixMs = GameManager.NowMs - (long)(600000 * (i % 2 == 0 ? 1.1f : 0.7f));
            }
            manager.AddRefresh();
            yield return new WaitForSeconds(3f);
            yield return Shot("3_farm.png");

            FarmPlot.All[1].OnTapped(); // water
            FarmPlot.All[1].OnTapped(); // offer to finish
            yield return new WaitForSeconds(0.3f);
            yield return Shot("4_speedup.png");
            Click("Close");

            foreach (UpgradeId id in new[]
                     {
                         UpgradeId.CafeTable, UpgradeId.CafeTable, UpgradeId.DecorHerbShelf, UpgradeId.DecorFairyLights,
                         UpgradeId.DecorWindowBench, UpgradeId.DecorCoffeeArt
                     })
                manager.Purchase(id);
            Click("Toggle");
            yield return new WaitForSeconds(6f);
            yield return Shot("5_cafe.png");

            var cafe = Object.FindAnyObjectByType<CafeWorld>();
            var first = cafe.Seats[0];
            first.Reply(5);
            manager.CookRecipe(first.Order);
            first.OnTapped();
            yield return new WaitForSeconds(0.3f);
            yield return Shot("6_serve.png");
            yield return new WaitForSeconds(3f);

            foreach (var name in new[] { "BookButton", "MenuButton", "Settings" })
            {
                Click(name);
                yield return new WaitForSeconds(0.3f);
                yield return Shot("7_" + name + ".png");
                Click("Close");
                yield return null;
            }

            manager.SetLanguage(false);
            yield return new WaitForSeconds(0.5f);
            yield return Shot("8_english.png");
            Application.Quit();
        }

        private static void Click(string name)
        {
            var found = GameObject.Find(name);
            if (found == null) Debug.LogError("Preview: no button " + name);
            else found.GetComponent<Button>().onClick.Invoke();
        }

        private IEnumerator Shot(string file)
        {
            yield return new WaitForEndOfFrame();
            var texture = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(_folder, file), texture.EncodeToPNG());
            Destroy(texture);
        }
    }
}
#endif
