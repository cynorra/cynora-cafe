using System.Collections;
using System.Collections.Generic;
using TarlaKafe.Core;
using UnityEngine;

namespace TarlaKafe.World
{
    /// <summary>Builds the cafe room and keeps one customer per table.</summary>
    public class CafeWorld : MonoBehaviour
    {
        private static readonly Vector3[] TablePositions =
        {
            new Vector3(-2.0f, 0f, 0.5f), new Vector3(1.4f, 0f, -1.9f), new Vector3(1.7f, 0f, 0.2f), new Vector3(-1.5f, 0f, -2.3f)
        };
        private static readonly Vector3 SeatOffset = new Vector3(0f, 0f, 0.95f);
        private static readonly Vector3 DoorOffset = new Vector3(-3.6f, 0f, -3.6f);
        private const float RespawnDelay = 3f;

        private readonly CustomerAgent[] _seats = new CustomerAgent[Upgrades.MaxTables];
        private readonly Transform[] _tables = new Transform[Upgrades.MaxTables];
        private readonly bool[] _waiting = new bool[Upgrades.MaxTables];
        private readonly Dictionary<UpgradeId, GameObject> _decor = new Dictionary<UpgradeId, GameObject>();
        private int _nextCharacter;

        public IReadOnlyList<CustomerAgent> Seats => _seats;

        private void Start()
        {
            BuildRoom();
            GameManager.Instance.OnStateChanged += Apply;
            GameManager.Instance.OnProgressReset += ClearSeats;
            Apply();
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= Apply;
                GameManager.Instance.OnProgressReset -= ClearSeats;
            }
        }

        private void ClearSeats()
        {
            StopAllCoroutines();
            for (int i = 0; i < _seats.Length; i++)
            {
                if (_seats[i] != null) Destroy(_seats[i].gameObject);
                _seats[i] = null;
                _waiting[i] = false;
            }
            _nextCharacter = 0;
        }

        /// <summary>Shows the tables and decorations that have been bought and seats customers at new tables.</summary>
        private void Apply()
        {
            var state = GameManager.Instance.State;
            for (int i = 0; i < _tables.Length; i++)
            {
                bool open = i < state.CafeTables;
                _tables[i].gameObject.SetActive(open);
                if (!open && _seats[i] != null)
                {
                    Destroy(_seats[i].gameObject);
                    _seats[i] = null;
                    _waiting[i] = false;
                }
                if (open && _seats[i] == null && !_waiting[i]) Spawn(i);
            }
            foreach (var pair in _decor) pair.Value.SetActive(state.UnlockedDecor.Contains(pair.Key.ToString()));
        }

        private static readonly Color Wall = new Color(1f, 0.89f, 0.70f);
        private static readonly Color Panel = new Color(0.40f, 0.68f, 0.60f);
        private static readonly Color Trim = new Color(0.62f, 0.38f, 0.22f);
        private static readonly Color Cream = new Color(1f, 0.96f, 0.86f);
        private static readonly Color Berry = new Color(0.90f, 0.32f, 0.30f);
        private static readonly Color Glass = new Color(0.55f, 0.84f, 0.98f);

        private void BuildRoom()
        {
            BuildShell();
            BuildOutside();

            // Left on screen: the counter wall (z = +4).
            for (int i = 0; i < 3; i++) ModelLibrary.TryLoad("Cafe_Counter", transform, new Vector3(0.55f + i * 1.07f, 0f, 2.75f));
            ModelLibrary.TryLoad("Cafe_CoffeeMachine", transform, new Vector3(0.45f, 1.07f, 2.75f));
            ModelLibrary.TryLoad("Food/cupcake", transform, new Vector3(1.35f, 1.07f, 2.7f));
            ModelLibrary.TryLoad("Food/cupcake", transform, new Vector3(1.75f, 1.07f, 2.8f));
            ModelLibrary.TryLoad("Food/cup-coffee", transform, new Vector3(2.25f, 1.07f, 2.65f));
            ModelLibrary.TryLoad("Food/cup-coffee", transform, new Vector3(2.55f, 1.07f, 2.85f));
            ModelLibrary.TryLoad("Furniture/plantSmall1", transform, new Vector3(3.0f, 1.07f, 2.75f));
            for (int i = 0; i < 3; i++) ModelLibrary.TryLoad("Furniture/stoolBar", transform, new Vector3(0.55f + i * 1.07f, 0f, 1.95f));

            Shelf(new Vector3(1.6f, 1.75f, 3.87f));
            Window(new Vector3(-1.7f, 1.45f, 3.98f), 0f);
            Window(new Vector3(3.98f, 1.45f, -1.7f), 90f);
            Menu(new Vector3(3.97f, 1.5f, 1.2f));
            BuildDecor();

            ModelLibrary.TryLoad("Furniture/pottedPlant", transform, new Vector3(3.45f, 0f, 3.45f));
            ModelLibrary.TryLoad("Furniture/pottedPlant", transform, new Vector3(3.4f, 0f, -3.4f));
            ModelLibrary.TryLoad("Furniture/lampRoundFloor", transform, new Vector3(3.5f, 0f, -0.9f));

            for (int i = 0; i < TablePositions.Length; i++)
            {
                var table = ModelLibrary.Group("Table_" + (i + 1), transform, TablePositions[i]).transform;
                _tables[i] = table;
                Rug(table, new Vector3(0f, 0f, 0.4f));
                if (ModelLibrary.TryLoad("Cafe_Table", table, Vector3.zero) == null)
                    ModelLibrary.Part(PrimitiveType.Cylinder, table, new Vector3(0f, 0.4f, 0f), new Vector3(1f, 0.4f, 1f), Trim);
                ModelLibrary.TryLoad("Cafe_Chair", table, SeatOffset);
                ModelLibrary.TryLoad("Food/cup-coffee", table, new Vector3(-0.22f, 0.78f, -0.1f));
                ModelLibrary.TryLoad("Food/cupcake", table, new Vector3(0.24f, 0.78f, 0.06f));
            }
        }

        private Transform DecorGroup(UpgradeId id)
        {
            var group = ModelLibrary.Group(id.ToString(), transform, Vector3.zero);
            _decor[id] = group;
            return group.transform;
        }

        private void BuildDecor()
        {
            // Herbs in pots on the left wall.
            var herbs = DecorGroup(UpgradeId.DecorHerbShelf);
            ModelLibrary.Block(herbs, new Vector3(-3.35f, 1.55f, 3.85f), new Vector3(1.1f, 0.08f, 0.32f), Trim, 0.02f);
            for (int i = 0; i < 3; i++)
                ModelLibrary.TryLoad("Furniture/plantSmall1", herbs, new Vector3(-3.7f + i * 0.36f, 1.59f, 3.83f));
            ModelLibrary.TryLoad("Furniture/pottedPlant", herbs, new Vector3(-3.4f, 0f, 3.4f));

            Lights(DecorGroup(UpgradeId.DecorFairyLights));

            // Cushioned bench under the right-hand window.
            var bench = DecorGroup(UpgradeId.DecorWindowBench);
            ModelLibrary.Block(bench, new Vector3(3.65f, 0.22f, -2.0f), new Vector3(0.55f, 0.44f, 1.9f), Trim);
            ModelLibrary.Block(bench, new Vector3(3.65f, 0.5f, -2.0f), new Vector3(0.52f, 0.14f, 1.84f), Berry);
            for (int i = 0; i < 3; i++)
                ModelLibrary.Block(bench, new Vector3(3.8f, 0.72f, -2.65f + i * 0.65f), new Vector3(0.14f, 0.34f, 0.42f),
                    i == 1 ? Cream : new Color(0.98f, 0.76f, 0.25f), 0.07f);

            var art = DecorGroup(UpgradeId.DecorCoffeeArt);
            ModelLibrary.Block(art, new Vector3(-0.2f, 1.75f, 3.94f), new Vector3(0.8f, 1f, 0.08f), Trim, 0.03f);
            ModelLibrary.Block(art, new Vector3(-0.2f, 1.75f, 3.89f), new Vector3(0.66f, 0.86f, 0.04f), Cream, 0.01f);
            ModelLibrary.Block(art, new Vector3(-0.2f, 1.62f, 3.86f), new Vector3(0.36f, 0.3f, 0.03f), Berry, 0.08f);
            ModelLibrary.Block(art, new Vector3(0.02f, 1.65f, 3.865f), new Vector3(0.14f, 0.16f, 0.02f), Berry, 0.05f);
            for (int side = -1; side <= 1; side += 2)
                ModelLibrary.Block(art, new Vector3(-0.2f + side * 0.08f, 1.95f, 3.865f), new Vector3(0.05f, 0.22f, 0.02f), Panel, 0.02f);
        }

        private void BuildShell()
        {
            var floor = ModelLibrary.Part(PrimitiveType.Cube, transform, new Vector3(0f, -0.15f, 0f), new Vector3(8f, 0.32f, 8f), Color.white);
            floor.GetComponent<Renderer>().sharedMaterial = ModelLibrary.Textured(
                Scenery.Planks(new Color(0.90f, 0.66f, 0.42f), 4), Color.white, Vector2.one * 1.5f);
            ModelLibrary.Block(transform, new Vector3(0f, -0.2f, -4.05f), new Vector3(8.3f, 0.44f, 0.16f), Trim);
            ModelLibrary.Block(transform, new Vector3(-4.05f, -0.2f, 0f), new Vector3(0.16f, 0.44f, 8.3f), Trim);

            ModelLibrary.Block(transform, new Vector3(0.1f, 1.3f, 4.15f), new Vector3(8.5f, 2.8f, 0.3f), Wall);
            ModelLibrary.Block(transform, new Vector3(4.15f, 1.3f, -0.05f), new Vector3(0.3f, 2.8f, 8.2f), Wall);
            ModelLibrary.Block(transform, new Vector3(0.1f, 2.76f, 4.15f), new Vector3(8.6f, 0.18f, 0.42f), Trim);
            ModelLibrary.Block(transform, new Vector3(4.15f, 2.76f, -0.05f), new Vector3(0.42f, 0.18f, 8.3f), Trim);

            // Wainscot with a rail, and a striped upper wall.
            ModelLibrary.Block(transform, new Vector3(0f, 0.42f, 3.98f), new Vector3(8f, 0.84f, 0.08f), Panel, 0.02f);
            ModelLibrary.Block(transform, new Vector3(3.98f, 0.42f, 0f), new Vector3(0.08f, 0.84f, 8f), Panel, 0.02f);
            ModelLibrary.Block(transform, new Vector3(0f, 0.87f, 3.94f), new Vector3(8f, 0.09f, 0.14f), Cream, 0.03f);
            ModelLibrary.Block(transform, new Vector3(3.94f, 0.87f, 0f), new Vector3(0.14f, 0.09f, 8f), Cream, 0.03f);
            for (int i = -5; i <= 5; i++)
            {
                var stripe = new Color(0.98f, 0.83f, 0.60f);
                ModelLibrary.Block(transform, new Vector3(i * 0.72f, 1.8f, 3.995f), new Vector3(0.26f, 1.78f, 0.015f), stripe, 0.005f);
                ModelLibrary.Block(transform, new Vector3(3.995f, 1.8f, i * 0.72f), new Vector3(0.015f, 1.78f, 0.26f), stripe, 0.005f);
            }
        }

        private void BuildOutside()
        {
            var ground = ModelLibrary.Part(PrimitiveType.Cube, transform, new Vector3(0f, -0.62f, 0f), new Vector3(44f, 0.5f, 44f), Color.white);
            ground.GetComponent<Renderer>().sharedMaterial = ModelLibrary.Textured(
                Scenery.Mottled(new Color(0.45f, 0.70f, 0.22f), new Color(0.58f, 0.80f, 0.27f), 17), Color.white, Vector2.one * 6f);

            var street = ModelLibrary.Group("Garden", transform, new Vector3(0f, -0.37f, 0f)).transform;
            for (int i = 0; i < 9; i++)
            {
                ModelLibrary.Block(street, new Vector3(-4.8f - i * 0.62f, 0.02f, -4.8f - i * 0.62f), new Vector3(1f, 0.06f, 1f),
                    new Color(0.86f, 0.80f, 0.68f), 0.02f).transform.localRotation = Quaternion.Euler(0f, (i % 2) * 12f - 6f, 0f);
            }
            for (int i = 0; i < 12; i++)
            {
                float t = -4.4f + i * 0.8f;
                if (i % 2 == 0) Scenery.Flowers(street, new Vector3(t, 0f, -5.0f), 40 + i);
                else Scenery.Flowers(street, new Vector3(-5.0f, 0f, t), 60 + i);
            }
            string[] trees = { "Nature/tree_default", "Nature/tree_oak" };
            Vector3[] spots =
            {
                new Vector3(-3f, 0f, 6f), new Vector3(0.5f, 0f, 6.6f), new Vector3(4f, 0f, 6.2f), new Vector3(6.4f, 0f, 3.6f),
                new Vector3(6.6f, 0f, 0f), new Vector3(6.2f, 0f, -3.6f), new Vector3(-6.4f, 0f, 3.4f), new Vector3(3.4f, 0f, -6.6f),
                new Vector3(7.8f, 0f, 7.4f), new Vector3(-7.5f, 0f, 7f), new Vector3(7f, 0f, -7.5f)
            };
            for (int i = 0; i < spots.Length; i++)
            {
                var tree = ModelLibrary.TryLoad(trees[i % 2], street, spots[i]);
                if (tree != null) tree.transform.localScale = Vector3.one * (1.6f + (i % 3) * 0.3f);
            }
            Scenery.Chicken(street, new Vector3(-6f, 0f, -1.5f), 9);
        }

        private void Window(Vector3 position, float yaw)
        {
            var window = ModelLibrary.Group("Window", transform, position).transform;
            window.localRotation = Quaternion.Euler(0f, yaw, 0f);
            ModelLibrary.Block(window, Vector3.zero, new Vector3(1.9f, 1.35f, 0.1f), Trim, 0.04f);
            var glass = ModelLibrary.Block(window, new Vector3(0f, 0f, -0.04f), new Vector3(1.68f, 1.13f, 0.06f), Glass, 0.02f);
            glass.GetComponent<Renderer>().sharedMaterial = ModelLibrary.Textured(Texture2D.whiteTexture, Glass, Vector2.one, 0.25f);
            ModelLibrary.Block(window, new Vector3(0f, 0f, -0.08f), new Vector3(0.07f, 1.13f, 0.04f), Cream, 0.01f);
            ModelLibrary.Block(window, new Vector3(0f, 0f, -0.08f), new Vector3(1.68f, 0.07f, 0.04f), Cream, 0.01f);
            ModelLibrary.Block(window, new Vector3(0f, -0.7f, -0.14f), new Vector3(2f, 0.12f, 0.3f), Cream, 0.04f);
            ModelLibrary.Block(window, new Vector3(0f, 0.74f, -0.13f), new Vector3(2.1f, 0.09f, 0.09f), Trim, 0.04f);
            for (int side = -1; side <= 1; side += 2)
            {
                ModelLibrary.Block(window, new Vector3(side * 0.82f, 0.1f, -0.12f), new Vector3(0.34f, 1.2f, 0.1f), Berry, 0.05f);
                ModelLibrary.Block(window, new Vector3(side * 0.82f, -0.18f, -0.14f), new Vector3(0.39f, 0.09f, 0.14f), Cream, 0.03f);
            }
        }

        private void Shelf(Vector3 position)
        {
            Color[] jars = { Berry, new Color(0.98f, 0.76f, 0.25f), Panel, Cream, new Color(0.55f, 0.35f, 0.22f) };
            for (int row = 0; row < 2; row++)
            {
                float y = row * 0.5f;
                ModelLibrary.Block(transform, position + new Vector3(0f, y, 0f), new Vector3(2.5f, 0.08f, 0.3f), Trim, 0.02f);
                for (int i = 0; i < 6; i++)
                {
                    var at = position + new Vector3(-1.0f + i * 0.4f, y + 0.04f, 0f);
                    float h = 0.2f + ((i + row) % 3) * 0.05f;
                    ModelLibrary.Shape(MeshFactory.Frustum(0.11f, 0.11f, h, 10), transform, at, jars[(i + row * 2) % jars.Length]);
                    ModelLibrary.Shape(MeshFactory.Frustum(0.08f, 0.08f, 0.05f, 10), transform, at + Vector3.up * h, Trim);
                }
            }
        }

        private void Menu(Vector3 position)
        {
            ModelLibrary.Block(transform, position, new Vector3(0.08f, 1.2f, 1.5f), Trim, 0.03f);
            ModelLibrary.Block(transform, position + new Vector3(-0.04f, 0f, 0f), new Vector3(0.04f, 1.02f, 1.32f), new Color(0.18f, 0.27f, 0.24f), 0.01f);
            float[] widths = { 0.7f, 0.95f, 0.6f, 0.85f };
            for (int i = 0; i < widths.Length; i++)
            {
                ModelLibrary.Block(transform, position + new Vector3(-0.07f, 0.3f - i * 0.2f, 0.05f), new Vector3(0.015f, 0.06f, widths[i]),
                    i == 0 ? new Color(0.98f, 0.80f, 0.30f) : Cream, 0.005f);
            }
        }

        /// <summary>A sagging string of warm bulbs along both walls.</summary>
        private void Lights(Transform parent)
        {
            var bulb = ModelLibrary.Textured(Texture2D.whiteTexture, new Color(1f, 0.84f, 0.40f), Vector2.one, 0.7f);
            for (int i = 0; i <= 18; i++)
            {
                float t = -3.8f + i * 0.42f;
                float y = 2.62f - Mathf.Abs(Mathf.Sin(i * Mathf.PI / 6f)) * 0.2f;
                foreach (var at in new[] { new Vector3(t, y, 3.9f), new Vector3(3.9f, y, t) })
                    ModelLibrary.Ball(parent, at, Vector3.one * 0.11f, Color.white).GetComponent<Renderer>().sharedMaterial = bulb;
            }
        }

        private void Rug(Transform parent, Vector3 position)
        {
            float[] sizes = { 2.5f, 2.15f, 1.55f };
            Color[] colors = { Berry, Cream, new Color(0.94f, 0.56f, 0.40f) };
            for (int i = 0; i < sizes.Length; i++)
            {
                ModelLibrary.Part(PrimitiveType.Cylinder, parent, position + new Vector3(0f, 0.014f + i * 0.004f, 0f),
                    new Vector3(sizes[i], 0.006f, sizes[i]), colors[i]);
            }
        }

        private void Spawn(int seatIndex)
        {
            var manager = GameManager.Instance;
            if (manager == null || seatIndex >= manager.State.CafeTables) return;

            var card = NextCharacter();
            var agent = ModelLibrary.Group("Customer_" + card.Id, transform, Vector3.zero).AddComponent<CustomerAgent>();
            _seats[seatIndex] = agent;

            Vector3 seat = transform.position + TablePositions[seatIndex] + SeatOffset;
            agent.Init(card.Id, PickOrder(card, manager.State.StarLevel), transform.position + DoorOffset, seat, left =>
            {
                _seats[seatIndex] = null;
                Destroy(left.gameObject);
                StartCoroutine(Respawn(seatIndex));
            });
        }

        private IEnumerator Respawn(int seatIndex)
        {
            _waiting[seatIndex] = true;
            yield return new WaitForSeconds(RespawnDelay);
            _waiting[seatIndex] = false;
            Spawn(seatIndex);
        }

        private CharacterCard NextCharacter()
        {
            // Skip characters that are already in the room.
            for (int attempt = 0; attempt < CharacterCatalog.Characters.Count; attempt++)
            {
                var card = CharacterCatalog.Characters[_nextCharacter++ % CharacterCatalog.Characters.Count];
                if (System.Array.Find(_seats, s => s != null && s.Character == card.Id) == null) return card;
            }
            return CharacterCatalog.Characters[0];
        }

        /// <summary>
        /// Coffee takes four hours to grow. Without beans in stock or in the ground, a coffee order
        /// would block its table for that long, so it is not asked for.
        /// </summary>
        private static bool CanSoonMake(RecipeId id)
        {
            var manager = GameManager.Instance;
            if (manager.GetRecipeCount(id) > 0) return true;
            if (!EconomyCatalog.GetRecipe(id).CropIngredients.TryGetValue(CropId.Coffee, out int need)) return true;
            return manager.GetCropCount(CropId.Coffee) >= need
                || manager.State.FarmPlots.Exists(p => p.IsPlanted && p.Crop == CropId.Coffee);
        }

        /// <summary>Favourites first (especially ones on today's menu), sometimes whatever the menu offers.</summary>
        private static RecipeId PickOrder(CharacterCard card, int star)
        {
            var manager = GameManager.Instance;
            var favorites = card.FavoriteRecipes.FindAll(r => EconomyCatalog.IsRecipeAvailable(r, star) && CanSoonMake(r));
            var menu = new List<RecipeId>();
            var all = new List<RecipeId>();
            foreach (var recipe in EconomyCatalog.Recipes)
            {
                if (!EconomyCatalog.IsRecipeAvailable(recipe.Id, star) || !CanSoonMake(recipe.Id)) continue;
                all.Add(recipe.Id);
                if (manager.OnMenu(recipe.Id)) menu.Add(recipe.Id);
            }

            var liked = favorites.FindAll(manager.OnMenu);
            var pool = liked.Count > 0 ? liked : favorites;
            if (pool.Count == 0 || Random.value < 0.3f) pool = menu.Count > 0 && Random.value < 0.7f ? menu : all;
            return pool[Random.Range(0, pool.Count)];
        }
    }
}
