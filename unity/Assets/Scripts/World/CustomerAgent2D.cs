using System;
using System.Collections;
using TarlaKafe.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TarlaKafe.World
{
    /// <summary>
    /// Animated 2D persistent regular customer who walks from the cafe door to their table,
    /// displays a world-space speech bubble with their memory dialogue, and reacts happily when served!
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class CustomerAgent2D : MonoBehaviour
    {
        public CharacterId Character;
        public RecipeId OrderedRecipe;
        public SpriteRenderer BodyRenderer;
        public GameObject SpeechBubbleRoot;
        public Text SpeechBubbleText;
        public float WalkSpeed = 2.6f;

        private Vector3 _targetSeat;
        private Vector3 _doorPos;
        private bool _isSeated;
        private bool _isLeaving;
        private Action<CustomerAgent2D> _onLeftCafe;

        public void SpawnAndWalkToSeat(
            CharacterId charId,
            RecipeId recipeId,
            Vector3 doorPos,
            Vector3 seatPos,
            Action<CustomerAgent2D> onLeftCafe)
        {
            Character = charId;
            OrderedRecipe = recipeId;
            _doorPos = doorPos;
            _targetSeat = seatPos;
            _onLeftCafe = onLeftCafe;
            _isSeated = false;
            _isLeaving = false;

            transform.position = doorPos;
            var card = CharacterCatalog.Get(charId);
            if (BodyRenderer != null && card != null)
                BodyRenderer.color = card.AccentColor;

            if (SpeechBubbleRoot != null)
                SpeechBubbleRoot.SetActive(false);

            StopAllCoroutines();
            StartCoroutine(WalkTo(_targetSeat, onArrived: OnArrivedAtSeat));
        }

        private void OnArrivedAtSeat()
        {
            _isSeated = true;
            if (SpeechBubbleRoot != null) SpeechBubbleRoot.SetActive(true);
            if (SpeechBubbleText != null && GameManager.Instance != null)
            {
                var card = CharacterCatalog.Get(Character);
                var rDef = EconomyCatalog.GetRecipe(OrderedRecipe);
                string cName = GameManager.Instance.State.IsTurkish ? card.NameTr : card.NameEn;
                string rName = GameManager.Instance.State.IsTurkish ? rDef.NameTr : rDef.NameEn;
                string quote = GameManager.Instance.BuildCustomerDialogue(Character, OrderedRecipe);
                SpeechBubbleText.text = $"{cName}: \"{quote}\"\n[{rName}]";
            }
        }

        private void OnMouseDown()
        {
            if (!_isSeated || _isLeaving || GameManager.Instance == null) return;
            if (GameManager.Instance.ServeCustomer(Character, OrderedRecipe))
            {
                _isLeaving = true;
                _isSeated = false;
                if (SpeechBubbleText != null)
                    SpeechBubbleText.text = GameManager.Instance.State.IsTurkish ? "Teşekkürler! Harikaydı!" : "Thank you! Delicious!";
                StartCoroutine(CelebrateAndLeave());
            }
        }

        private IEnumerator CelebrateAndLeave()
        {
            // Happy hop bounce
            Vector3 start = transform.position;
            float t = 0f;
            while (t < 0.35f)
            {
                t += Time.deltaTime;
                transform.position = start + Vector3.up * (Mathf.Sin((t / 0.35f) * Mathf.PI) * 0.35f);
                yield return null;
            }
            transform.position = start;
            yield return new WaitForSeconds(0.55f);

            if (SpeechBubbleRoot != null) SpeechBubbleRoot.SetActive(false);
            yield return WalkTo(_doorPos, onArrived: () => _onLeftCafe?.Invoke(this));
        }

        private IEnumerator WalkTo(Vector3 dest, Action onArrived)
        {
            while (Vector3.Distance(transform.position, dest) > 0.06f)
            {
                Vector3 next = Vector3.MoveTowards(transform.position, dest, WalkSpeed * Time.deltaTime);
                // Cozy waddle bob while walking
                next.y += Mathf.Sin(Time.time * 12f) * 0.008f;
                transform.position = next;
                yield return null;
            }
            transform.position = dest;
            onArrived?.Invoke();
        }
    }
}
