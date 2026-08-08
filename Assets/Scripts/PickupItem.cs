using UnityEngine;

namespace JapaneseGarden
{
    /// <summary>
    /// Oggetto raccoglibile e trasportabile (katana, shuriken).
    ///
    /// Si occupa anche della caduta iniziale richiesta: in Awake garantisce
    /// la presenza di un Rigidbody non cinematico, quindi appena parte il gioco
    /// l'arma cade a terra dalla posizione in cui e' stata piazzata in scena.
    /// Non serve alcuno script aggiuntivo per la caduta.
    ///
    /// Mentre e' in mano il Rigidbody viene messo in kinematic e i Collider
    /// disattivati, cosi' l'oggetto non spinge il giocatore ne' resta incastrato
    /// nella geometria; al rilascio tutto torna com'era e riprende la fisica.
    /// </summary>
    [DisallowMultipleComponent]
    public class PickupItem : MonoBehaviour, IInteractable
    {
        [Header("Contenuto informativo")]
        [SerializeField] private string displayName = "Oggetto";

        [SerializeField, TextArea(3, 8)]
        private string description = "Descrizione da compilare.";

        [Header("Presa")]
        [Tooltip("Rotazione locale con cui l'oggetto si orienta in mano. " +
                 "Regolala se l'arma appare storta quando la raccogli.")]
        [SerializeField] private Vector3 heldLocalEuler = Vector3.zero;

        [Tooltip("Offset locale rispetto al punto di presa")]
        [SerializeField] private Vector3 heldLocalOffset = Vector3.zero;

        [Header("Fisica iniziale")]
        [Tooltip("Massa assegnata al Rigidbody se viene creato automaticamente")]
        [SerializeField] private float mass = 1.5f;

        private Rigidbody _rb;
        private Collider[] _colliders;
        private bool _isHeld;

        public bool IsHeld => _isHeld;

        private void Awake()
        {
            _colliders = GetComponentsInChildren<Collider>();

            _rb = GetComponent<Rigidbody>();
            if (_rb == null)
            {
                // niente Rigidbody in scena: lo creiamo, cosi' l'arma cade
                // comunque al suolo all'avvio del gioco
                _rb = gameObject.AddComponent<Rigidbody>();
                _rb.mass = mass;
            }

            _rb.isKinematic = false;
            _rb.useGravity = true;
            // interpolazione: rende la caduta fluida a schermo anche a fps variabili
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            // rilevamento continuo: evita che un oggetto sottile come uno shuriken
            // attraversi il terreno se cade da una certa altezza
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            if (_colliders == null || _colliders.Length == 0)
            {
                Debug.LogWarning($"[PickupItem] '{name}' non ha alcun Collider: " +
                                 "cadra' attraverso il terreno. Aggiungi un Box o " +
                                 "Capsule Collider (evita il Mesh Collider non convex " +
                                 "sugli oggetti con Rigidbody).", this);
            }
        }

        // ---------------------------------------------------------------- IInteractable

        public string GetDisplayName() => displayName;

        public string GetDescription() => description;

        public string GetPromptVerb() => "Raccogli";

        public bool CanInteract(PlayerInteractor interactor)
        {
            // non raccoglibile se gia' in mano o se il giocatore ha le mani piene
            return !_isHeld && !interactor.IsHoldingItem;
        }

        public void Interact(PlayerInteractor interactor)
        {
            interactor.PickUp(this);
        }

        // ---------------------------------------------------------------- presa e rilascio

        /// <summary>Chiamato dal PlayerInteractor quando l'oggetto viene raccolto.</summary>
        public void OnPickedUp(Transform holdPoint)
        {
            _isHeld = true;

            _rb.isKinematic = true;
            _rb.useGravity = false;
            SetCollidersEnabled(false);

            transform.SetParent(holdPoint, false);
            transform.localPosition = heldLocalOffset;
            transform.localRotation = Quaternion.Euler(heldLocalEuler);
        }

        /// <summary>Chiamato dal PlayerInteractor quando l'oggetto viene lasciato.</summary>
        public void OnDropped(Vector3 impulse)
        {
            _isHeld = false;

            transform.SetParent(null, true);

            SetCollidersEnabled(true);
            _rb.isKinematic = false;
            _rb.useGravity = true;

            // piccola spinta in avanti, cosi' l'oggetto non cade sui piedi
            _rb.AddForce(impulse, ForceMode.Impulse);
        }

        private void SetCollidersEnabled(bool value)
        {
            if (_colliders == null) return;

            for (int i = 0; i < _colliders.Length; i++)
            {
                if (_colliders[i] != null)
                {
                    _colliders[i].enabled = value;
                }
            }
        }

#if UNITY_EDITOR
        private void Reset()
        {
            displayName = gameObject.name;
        }
#endif
    }
}
