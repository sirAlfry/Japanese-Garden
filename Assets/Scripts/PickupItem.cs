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

        [Header("Presa — regolabili DAL VIVO in Play Mode")]
        [Tooltip("Rotazione locale con cui l'oggetto si orienta in mano. " +
                 "Modificala mentre tieni l'oggetto: l'effetto e' immediato.")]
        [SerializeField] private Vector3 heldLocalEuler = Vector3.zero;

        [Tooltip("Spostamento rispetto al punto di presa. X destra/sinistra, " +
                 "Y alto/basso, Z avanti/indietro")]
        [SerializeField] private Vector3 heldLocalOffset = Vector3.zero;

        [Tooltip("Ingrandimento dell'oggetto mentre e' in mano. Lascia 1 per la " +
                 "dimensione reale; alza leggermente se un'arma piccola come lo " +
                 "shuriken risulta poco leggibile a schermo")]
        [SerializeField] private float heldScaleMultiplier = 1f;

        [Header("Fisica iniziale")]
        [Tooltip("Massa assegnata al Rigidbody se viene creato automaticamente")]
        [SerializeField] private float mass = 1.5f;

        [Header("Collisione col giocatore")]
        [Tooltip("Se attivo il giocatore attraversa l'oggetto lasciato a terra invece di " +
                 "inciamparci o spingerlo. L'oggetto continua comunque a collidere col " +
                 "terreno, quindi cade e si appoggia normalmente.")]
        [SerializeField] private bool ignorePlayerCollision = true;

        private Rigidbody _rb;
        private Collider[] _colliders;
        private Collider _playerCollider;
        private bool _isHeld;
        private Vector3 _baseScale = Vector3.one;
        private bool _baseScaleCached;

        public bool IsHeld => _isHeld;

        private void Awake()
        {
            // PROMEMORIA (nessun log a runtime, per non sporcare la Console):
            // - l'oggetto non deve MAI essere marcato Static: lo Static Batching lo
            //   ingloba in una mesh combinata e a schermo resterebbe immobile anche
            //   se il Rigidbody continua a muovere il Transform
            // - non deve essere figlio di un altro oggetto dotato di Rigidbody:
            //   i Rigidbody annidati danno comportamenti imprevedibili
            // - serve un Collider convesso (Box, Capsule, o Mesh Collider con
            //   Convex spuntato), altrimenti cade attraverso il terreno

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
            // eventuali Freeze Position/Rotation impostati a mano impedirebbero la
            // caduta pur con gravita' attiva: li azzeriamo
            _rb.constraints = RigidbodyConstraints.None;
            _rb.detectCollisions = true;
            // interpolazione: rende la caduta fluida a schermo anche a fps variabili
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            // rilevamento continuo: evita che un oggetto sottile come uno shuriken
            // attraversi il terreno se cade da una certa altezza
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        }

        private void Start()
        {
            // in Start (non in Awake) per essere certi che il giocatore esista gia'
            CachePlayerCollider();
            ApplyPlayerCollisionIgnore();
        }

        /// <summary>
        /// Individua il collider del giocatore: prima il CharacterController
        /// (che e' esso stesso un Collider), poi come ripiego l'oggetto col tag "Player".
        /// </summary>
        private void CachePlayerCollider()
        {
            if (!ignorePlayerCollision) return;

            CharacterController cc = FindAnyObjectByType<CharacterController>();
            if (cc != null)
            {
                _playerCollider = cc;
                return;
            }

            GameObject tagged = GameObject.FindGameObjectWithTag("Player");
            if (tagged != null)
            {
                _playerCollider = tagged.GetComponent<Collider>();
            }

        }

        /// <summary>
        /// Disattiva la collisione fisica tra questo oggetto e il giocatore, lasciando
        /// intatta quella col resto della scena.
        ///
        /// Va richiamata ogni volta che i Collider vengono riattivati: Unity non
        /// conserva lo stato di IgnoreCollision attraverso un ciclo disable/enable.
        /// </summary>
        private void ApplyPlayerCollisionIgnore()
        {
            if (!ignorePlayerCollision) return;
            if (_playerCollider == null || _colliders == null) return;

            for (int i = 0; i < _colliders.Length; i++)
            {
                if (_colliders[i] != null)
                {
                    Physics.IgnoreCollision(_colliders[i], _playerCollider, true);
                }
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

            // memorizziamo la scala originale per poterla ripristinare al rilascio
            if (!_baseScaleCached)
            {
                _baseScale = transform.localScale;
                _baseScaleCached = true;
            }

            transform.SetParent(holdPoint, false);
            ApplyHeldTransform();
        }

        /// <summary>
        /// Riapplica posizione, rotazione e scala della presa a ogni frame mentre
        /// l'oggetto e' in mano.
        ///
        /// Il costo e' trascurabile (un solo oggetto alla volta) e in cambio si
        /// possono regolare i valori direttamente in Play Mode vedendo il risultato
        /// istante per istante, invece di uscire e rientrare a ogni tentativo.
        /// Usa LateUpdate cosi' da applicarsi dopo che la camera ha gia' aggiornato
        /// la propria rotazione, evitando lo scatto di un frame.
        /// </summary>
        private void LateUpdate()
        {
            if (_isHeld)
            {
                ApplyHeldTransform();
            }
        }

        private void ApplyHeldTransform()
        {
            transform.localPosition = heldLocalOffset;
            transform.localRotation = Quaternion.Euler(heldLocalEuler);
            transform.localScale = _baseScale * Mathf.Max(0.01f, heldScaleMultiplier);
        }

        /// <summary>Chiamato dal PlayerInteractor quando l'oggetto viene lasciato.</summary>
        public void OnDropped(Vector3 impulse)
        {
            _isHeld = false;

            transform.SetParent(null, true);

            // ripristina la dimensione reale, annullando l'eventuale ingrandimento
            // applicato per la sola visualizzazione in mano
            if (_baseScaleCached)
            {
                transform.localScale = _baseScale;
            }

            SetCollidersEnabled(true);

            // Unity non conserva IgnoreCollision attraverso un ciclo disable/enable
            // dei Collider: va riapplicato ora che sono tornati attivi, altrimenti
            // l'oggetto lasciato a terra tornerebbe a ostacolare il giocatore
            ApplyPlayerCollisionIgnore();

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
