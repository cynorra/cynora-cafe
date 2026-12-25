using System;
using System.Collections;
using TarlaKafe.Core;
using UnityEngine;

namespace TarlaKafe.World
{
    /// <summary>
    /// A regular customer: walks in, sits, shows a line (the HUD draws the bubble), leaves when served.
    /// Character models are looked up as Models/Customer_{CharacterId}.
    /// </summary>
    public class CustomerAgent : MonoBehaviour, ITappable
    {
        private const float WalkSpeed = 2.6f;

        public CharacterId Character { get; private set; }
        public RecipeId Order { get; private set; }
        public string Line { get; private set; } = "";
        public bool Waiting => _seated;
        public int ReplyBonus { get; private set; }
        private float _seatedAt;
        private bool _lineIsTurkish;
        public Vector3 BubbleAnchor => transform.position + Vector3.up * 2.3f;

        private Transform _body;
        private Vector3 _door;
        private bool _seated;
        private Action<CustomerAgent> _onLeft;

        public void Init(CharacterId character, RecipeId order, Vector3 door, Vector3 seat, Action<CustomerAgent> onLeft)
        {
            Character = character;
            Order = order;
            _door = door;
            _onLeft = onLeft;
            transform.position = door;

            var box = gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.9f, 0f);
            box.size = new Vector3(1.2f, 1.8f, 1.2f);

            _body = ModelLibrary.Group("Body", transform, Vector3.zero).transform;
            if (ModelLibrary.TryLoad("Customer_" + character, _body, Vector3.zero) == null)
            {
                var accent = CharacterCatalog.Get(character).AccentColor;
                ModelLibrary.Part(PrimitiveType.Capsule, _body, new Vector3(0f, 0.65f, 0f), new Vector3(0.7f, 0.55f, 0.7f), accent);
                ModelLibrary.Part(PrimitiveType.Sphere, _body, new Vector3(0f, 1.45f, 0f), Vector3.one * 0.55f, new Color(0.96f, 0.80f, 0.66f));
            }

            StartCoroutine(Arrive(seat));
        }

        private IEnumerator Arrive(Vector3 seat)
        {
            yield return WalkTo(seat);
            transform.rotation = Quaternion.Euler(0f, 195f, 0f); // turn to the table, slightly toward the camera
            _seated = true;
            _seatedAt = Time.realtimeSinceStartup;
            Line = GameManager.Instance.BuildCustomerDialogue(Character, Order);
            _lineIsTurkish = GameManager.Instance.State.IsTurkish;
        }

        private void Update()
        {
            // Re-write the order line if the language is switched while the customer waits.
            if (_seated && _lineIsTurkish != GameManager.Instance.State.IsTurkish)
            {
                _lineIsTurkish = !_lineIsTurkish;
                Line = GameManager.Instance.BuildCustomerDialogue(Character, Order);
            }
            // A little breathing while waiting at the table.
            if (_body != null) _body.localScale = new Vector3(1f, 1f + (_seated ? Mathf.Sin(Time.time * 2.4f) * 0.015f : 0f), 1f);
        }

        /// <summary>One ready-made answer per visit; it raises the tip.</summary>
        public void Reply(int bonus)
        {
            if (!_seated || ReplyBonus > 0) return;
            ReplyBonus = bonus;
            Core.Sfx.Play(Core.Sound.Tap);
            var manager = GameManager.Instance;
            Line = manager.State.IsTurkish ? $"Ne tatlısın! (+{bonus} bahşiş)" : $"How sweet of you! (+{bonus} tip)";
        }

        public void OnTapped()
        {
            if (!_seated) return;
            var manager = GameManager.Instance;
            if (!manager.ServeCustomer(Character, Order, ReplyBonus, Time.realtimeSinceStartup - _seatedAt)) return;

            _seated = false;
            Line = manager.State.IsTurkish ? "Teşekkürler! Harikaydı!" : "Thank you! Delicious!";
            StartCoroutine(CelebrateAndLeave());
        }

        private IEnumerator CelebrateAndLeave()
        {
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                _body.localPosition = Vector3.up * (Mathf.Abs(Mathf.Sin(t / 0.4f * Mathf.PI)) * 0.35f);
                yield return null;
            }
            yield return new WaitForSeconds(0.6f);
            Line = "";
            yield return WalkTo(_door);
            _onLeft?.Invoke(this);
        }

        private IEnumerator WalkTo(Vector3 destination)
        {
            Vector3 direction = destination - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(direction);

            while ((transform.position - destination).sqrMagnitude > 0.0004f)
            {
                transform.position = Vector3.MoveTowards(transform.position, destination, WalkSpeed * Time.deltaTime);
                _body.localPosition = Vector3.up * (Mathf.Abs(Mathf.Sin(Time.time * 9f)) * 0.1f);
                yield return null;
            }
            transform.position = destination;
            _body.localPosition = Vector3.zero;
        }
    }
}
