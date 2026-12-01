using System.Collections.Generic;
using TarlaKafe.Core;
using UnityEngine;

namespace TarlaKafe.World
{
    /// <summary>
    /// Controls the live 2D Cafe world: spawns walking regular customers to seats,
    /// displays purchased decor items in the room, and pans camera smoothly between Farm & Cafe!
    /// </summary>
    public class CafeWorldController : MonoBehaviour
    {
        public Transform CameraRig;
        public Vector3 FarmCameraPos = new Vector3(0f, 0f, -10f);
        public Vector3 CafeCameraPos = new Vector3(14f, 0f, -10f);
        public float CameraPanSpeed = 8f;

        public Transform CafeDoorPoint;
        public Transform[] TableSeatPoints;
        public CustomerAgent2D CustomerTemplate;

        private bool _viewingCafe = false;
        private readonly Dictionary<int, CustomerAgent2D> _seated = new Dictionary<int, CustomerAgent2D>();
        private int _spawnCounter = 0;

        public bool IsViewingCafe => _viewingCafe;

        private void Start()
        {
            if (CameraRig == null && Camera.main != null)
                CameraRig = Camera.main.transform;
            if (CustomerTemplate != null)
                CustomerTemplate.gameObject.SetActive(false);

            SpawnMissingCustomers();
        }

        private void Update()
        {
            if (CameraRig != null)
            {
                Vector3 target = _viewingCafe ? CafeCameraPos : FarmCameraPos;
                CameraRig.position = Vector3.Lerp(CameraRig.position, target, Time.deltaTime * CameraPanSpeed);
            }
        }

        public void ShowFarm() => _viewingCafe = false;
        public void ShowCafe()
        {
            _viewingCafe = true;
            SpawnMissingCustomers();
        }

        public void ToggleWorld()
        {
            if (_viewingCafe) ShowFarm(); else ShowCafe();
        }

        public void SpawnMissingCustomers()
        {
            if (GameManager.Instance == null || CustomerTemplate == null || TableSeatPoints == null) return;
            int activeTables = Mathf.Min(GameManager.Instance.State.CafeTables, TableSeatPoints.Length);

            for (int i = 0; i < activeTables; i++)
            {
                if (_seated.ContainsKey(i)) continue;
                int seatIndex = i;

                var agent = Instantiate(CustomerTemplate, transform);
                agent.gameObject.SetActive(true);

                var charCard = CharacterCatalog.Characters[_spawnCounter % CharacterCatalog.Characters.Count];
                _spawnCounter++;

                // Pick an unlocked recipe (favoring character favorites)
                RecipeId chosen = RecipeId.Bread;
                foreach (var fav in charCard.FavoriteRecipes)
                {
                    if (EconomyCatalog.GetRecipe(fav).UnlockStar <= GameManager.Instance.State.StarLevel)
                    {
                        chosen = fav;
                        break;
                    }
                }

                _seated[seatIndex] = agent;
                Vector3 door = CafeDoorPoint != null ? CafeDoorPoint.position : CafeCameraPos + new Vector3(0f, -4.5f, 10f);
                agent.SpawnAndWalkToSeat(charCard.Id, chosen, door, TableSeatPoints[seatIndex].position, leftAgent =>
                {
                    _seated.Remove(seatIndex);
                    Destroy(leftAgent.gameObject);
                    SpawnMissingCustomers();
                });
            }
        }
    }
}
