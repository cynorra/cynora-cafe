using System.Collections.Generic;
using UnityEngine;

namespace TarlaKafe.World
{
    /// <summary>
    /// Visual factory. If a prefab or model named X exists under Assets/Resources/Models/X it is used,
    /// otherwise a placeholder is assembled from primitives. Dropping in art needs no code change.
    /// Models are expected to have their pivot at the bottom centre.
    /// </summary>
    public static class ModelLibrary
    {
        private static readonly Dictionary<Color, Material> Materials = new Dictionary<Color, Material>();

        // Game name -> asset path under Resources/Models (Kenney CC0 packs, see Assets/Art/Kenney).
        private static readonly Dictionary<string, string> Aliases = new Dictionary<string, string>
        {
            { "Crop_Wheat_0", "Nature/crops_leafsStageA" }, { "Crop_Wheat_1", "Nature/crops_wheatStageA" }, { "Crop_Wheat_2", "Nature/crops_wheatStageB" },
            { "Cafe_Counter", "Furniture/kitchenBar" }, { "Cafe_CoffeeMachine", "Furniture/kitchenCoffeeMachine" },
            { "Cafe_Table", "Furniture/tableRound" }, { "Cafe_Chair", "Furniture/chairCushion" },
            { "Farm_Fence", "Nature/fence_simple" },
            { "Customer_Selin", "Chars/character-a" }, { "Customer_KemalUsta", "Chars/character-b" }, { "Customer_Defne", "Chars/character-c" },
            { "Customer_Bora", "Chars/character-d" }, { "Customer_NineSukran", "Chars/character-e" },
        };

        // Models come from packs with different units and corner pivots: scale to a target height,
        // centre on the requested spot and sit the bottom exactly on it.
        private static readonly Dictionary<string, float> TargetHeights = new Dictionary<string, float>
        {
            { "Cafe_Chair", 0.95f }, { "Cafe_Table", 0.78f }, { "Cafe_Counter", 1.05f }, { "Cafe_CoffeeMachine", 0.55f },
            { "Food/cup-coffee", 0.2f }, { "Food/cupcake", 0.26f },
            { "Furniture/pottedPlant", 1.35f }, { "Furniture/lampRoundFloor", 1.7f }, { "Furniture/plantSmall1", 0.32f }, { "Furniture/stoolBar", 0.8f },
        };

        private static void Fit(GameObject go, float targetHeight, Vector3 localPos)
        {
            go.transform.localScale = Vector3.one;
            var bounds = WorldBounds(go);
            if (bounds.size.y < 0.0001f) return;
            go.transform.localScale = Vector3.one * (targetHeight / bounds.size.y);
            bounds = WorldBounds(go);
            var wanted = go.transform.parent != null ? go.transform.parent.TransformPoint(localPos) : localPos;
            go.transform.position += new Vector3(wanted.x - bounds.center.x, wanted.y - bounds.min.y, wanted.z - bounds.center.z);
        }

        private static Bounds WorldBounds(GameObject go)
        {
            var bounds = new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
            return bounds;
        }

        private static bool IsNature(string name) =>
            name.StartsWith("Nature/") || (Aliases.TryGetValue(name, out var a) && a.StartsWith("Nature/"));

        private static readonly Dictionary<Material, Material> Plain = new Dictionary<Material, Material>();
        private static readonly Dictionary<Material, Material> Recolored = new Dictionary<Material, Material>();
        private static readonly Dictionary<Material, Material> RecoloredCrops = new Dictionary<Material, Material>();
        private static Shader _toon;

        private static Shader Toon => _toon != null ? _toon : _toon = Resources.Load<Shader>("Shaders/TarlaToon");

        /// <summary>
        /// Moves imported materials to the game's shader. Kenney's nature palette is turquoise and orange,
        /// so for those it is also shifted to natural greens, browns and greys.
        /// </summary>
        private static void Restyle(GameObject go, bool nature, bool crop)
        {
            var cache = !nature ? Plain : crop ? RecoloredCrops : Recolored;
            foreach (var renderer in go.GetComponentsInChildren<Renderer>())
            {
                var shared = renderer.sharedMaterials;
                for (int i = 0; i < shared.Length; i++)
                {
                    var src = shared[i];
                    if (src == null) continue;
                    if (!cache.TryGetValue(src, out var dst) || dst == null)
                    {
                        var color = src.HasProperty("_Color") ? src.color : Color.white;
                        if (nature) color = Natural(color, crop);
                        dst = new Material(Toon) { color = color, enableInstancing = true };
                        if (src.HasProperty("_MainTex")) dst.mainTexture = src.mainTexture;
                        cache[src] = dst;
                    }
                    shared[i] = dst;
                }
                renderer.sharedMaterials = shared;
            }
        }

        private static Color Natural(Color source, bool crop)
        {
            Color.RGBToHSV(source, out float h, out float sat, out float v);
            if (sat > 0.25f && h > 0.38f && h < 0.58f) { h = 0.26f; sat = 0.68f; v = Mathf.Min(v, 0.74f); }       // teal -> leaf green
            else if (sat > 0.25f && (h < 0.12f || h > 0.95f)) { h = 0.065f; sat = 0.62f; v = Mathf.Min(v, 0.62f); } // orange -> wood brown
            else if (sat < 0.25f && crop) { h = 0.115f; sat = 0.76f; v = 0.98f; }                                           // pale crop -> golden wheat
            else if (sat < 0.25f) { v *= 0.82f; }                                                                  // pale -> stone grey
            var c = Color.HSVToRGB(h, sat, v);
            c.a = source.a;
            return c;
        }

        public static GameObject TryLoad(string name, Transform parent, Vector3 localPos)
        {
            var prefab = Resources.Load<GameObject>("Models/" + name);
            if (prefab == null && Aliases.TryGetValue(name, out var alias)) prefab = Resources.Load<GameObject>("Models/" + alias);
            if (prefab == null) return null;
            var go = Object.Instantiate(prefab, parent);
            go.name = name;
            go.transform.localPosition = localPos;
            if (TargetHeights.TryGetValue(name, out var targetHeight) || (name.StartsWith("Customer_") && (targetHeight = 1.8f) > 0f)) Fit(go, targetHeight, localPos);
            Restyle(go, IsNature(name), name.StartsWith("Crop_"));
            foreach (var col in go.GetComponentsInChildren<Collider>()) Object.Destroy(col);
            return go;
        }

        public static GameObject Group(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go;
        }

        public static GameObject Part(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            Paint(go.GetComponent<Renderer>(), color);
            return go;
        }

        public static void Paint(Renderer renderer, Color color)
        {
            if (!Materials.TryGetValue(color, out var mat) || mat == null)
            {
                mat = new Material(Toon) { color = color, enableInstancing = true };
                Materials[color] = mat;
            }
            renderer.sharedMaterial = mat;
        }

        /// <summary>A material of its own, for textured ground/floors and glowing lamps.</summary>
        public static Material Textured(Texture texture, Color color, Vector2 tiling, float glow = 0f)
        {
            var mat = new Material(Toon) { color = color, mainTexture = texture, mainTextureScale = tiling };
            mat.SetFloat("_Glow", glow);
            return mat;
        }

        public static GameObject Shape(Mesh mesh, Transform parent, Vector3 localPos, Color color, string name = "Shape")
        {
            var go = Group(name, parent, localPos);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            Paint(go.AddComponent<MeshRenderer>(), color);
            return go;
        }

        /// <summary>Box with softened edges, centred on localPos.</summary>
        public static GameObject Block(Transform parent, Vector3 localPos, Vector3 size, Color color, float radius = 0.06f)
        {
            return Shape(MeshFactory.RoundedBox(size, radius), parent, localPos, color, "Block");
        }

        public static GameObject Ball(Transform parent, Vector3 localPos, Vector3 scale, Color color)
        {
            return Part(PrimitiveType.Sphere, parent, localPos, scale, color);
        }
    }
}
