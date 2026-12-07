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
            yield return new WaitForSeconds(1.5f);
            // Show every look at once: ready, half grown, freshly planted and an empty plot.
            var manager = GameManager.Instance;
            var state = manager.State;
            state.StarLevel = 2;
            state.Xp = 110;
            var crops = new[] { CropId.Wheat, CropId.Tomato, CropId.Strawberry };
            var progress = new[] { 1.1f, 0.7f, 1.1f };
            for (int i = 0; i < state.FarmPlots.Count; i++)
            {
                var plot = state.FarmPlots[i];
                plot.IsPlanted = i < crops.Length;
                if (!plot.IsPlanted) continue;
                plot.Crop = crops[i];
                plot.DurationMs = 600000;
                plot.PlantedAtUnixMs = GameManager.NowMs - (long)(600000 * progress[i]);
                plot.Watered = false;
            }
            manager.AddGems(0); // refreshes the HUD
            yield return new WaitForSeconds(1f);
            yield return Shot("farm.png");

            // Exercise watering and harvesting so their effects and messages are visible.
            FarmPlot.All[1].OnTapped();
            FarmPlot.All[2].OnTapped();
            yield return new WaitForSeconds(0.3f);
            yield return Shot("harvest.png");
            yield return new WaitForSeconds(3f);

            GameObject.Find("Toggle").GetComponent<Button>().onClick.Invoke();
            yield return new WaitForSeconds(5f);
            yield return Shot("cafe.png");

            // Cook every order that has ingredients, then serve it.
            var cafe = Object.FindAnyObjectByType<CafeWorld>();
            foreach (var customer in cafe.Seats)
            {
                if (customer == null) continue;
                manager.CookRecipe(customer.Order);
                customer.OnTapped();
            }
            yield return new WaitForSeconds(0.3f);
            yield return Shot("serve.png");
            Application.Quit();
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
