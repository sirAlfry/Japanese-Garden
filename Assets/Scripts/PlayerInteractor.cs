using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace JapaneseGarden
{
    /// <summary>
    /// Cervello dell'interazione lato giocatore. Va sul PlayerCapsule.
    ///
    /// Ogni frame lancia un raycast dal centro della camera: se colpisce
    /// qualcosa che implementa IInteractable mostra il prompt, e alla pressione
    /// del tasto di interazione ne esegue l'azione. Gestisce inoltre l'oggetto
    /// eventualmente in mano e l'apertura/chiusura del pannello informativo.
    ///
    /// Comandi predefiniti:
    ///   E  interagisci (raccogli / osserva)
    ///   G  lascia cadere l'oggetto in mano
    ///   Esc  chiudi il pannello informativo
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerInteractor : MonoBehaviour
    {
        [Header("Rilevamento")]
        [Tooltip("Camera da cui parte il raycast. Se vuoto usa Camera.main")]
        [SerializeField] private Camera playerCamera;

        [Tooltip("Distanza massima di interazione, in metri")]
        [SerializeField] private float interactRange = 3.5f;

        [Tooltip("Layer considerati nel raycast. Lascia Everything salvo esigenze particolari")]
        [SerializeField] private LayerMask interactMask = ~0;

        [Header("Trasporto oggetti")]
        [Tooltip("Punto davanti alla camera dove viene tenuto l'oggetto. " +
                 "Se vuoto viene creato automaticamente")]
        [SerializeField] private Transform holdPoint;

        [Tooltip("Distanza del punto di presa davanti alla camera")]
        [SerializeField] private float holdDistance = 0.75f;

        [Tooltip("Altezza del punto di presa rispetto alla camera")]
        [SerializeField] private float holdHeight = -0.25f;

        [Tooltip("Spinta in avanti data all'oggetto quando viene lasciato")]
        [SerializeField] private float dropImpulse = 2.5f;

        [Header("UI")]
        [Tooltip("Se vuoto viene cercato in scena, e se manca del tutto viene creato")]
        [SerializeField] private InteractionUI ui;

        private IInteractable _focused;         // interagibile attualmente inquadrato
        private PickupItem _heldItem;           // oggetto in mano, se presente
        private ObservableObject _readingNow;   // oggetto di cui sto leggendo la scheda

        public bool IsHoldingItem => _heldItem != null;
        public PickupItem HeldItem => _heldItem;

        // ---------------------------------------------------------------- ciclo di vita

        private void Awake()
        {
            if (playerCamera == null)
            {
                playerCamera = GetComponentInChildren<Camera>();
            }

            if (playerCamera == null)
            {
                playerCamera = Camera.main;
            }

            if (playerCamera == null)
            {
                // senza camera il raycast non ha origine: disattiviamo il componente
                // invece di generare eccezioni a ogni frame. Se dovesse capitare,
                // assegna la camera manualmente nel campo Player Camera
                enabled = false;
                return;
            }

            EnsureHoldPoint();
            EnsureUI();
        }

        private void Update()
        {
            ScanForInteractable();
            HandleInput();
        }

        // ---------------------------------------------------------------- rilevamento

        private void ScanForInteractable()
        {
            _focused = null;

            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

            if (Physics.Raycast(ray, out RaycastHit hit, interactRange, interactMask,
                                QueryTriggerInteraction.Ignore))
            {
                // ignoriamo cio' che fa parte del giocatore stesso
                if (!hit.collider.transform.IsChildOf(transform))
                {
                    // GetComponentInParent copre il caso in cui il Collider stia
                    // su una mesh figlia mentre lo script e' sull'oggetto radice
                    _focused = hit.collider.GetComponentInParent<IInteractable>();
                }
            }

            UpdatePrompt();
        }

        private void UpdatePrompt()
        {
            if (_focused != null && _focused.CanInteract(this))
            {
                ui.ShowPrompt($"[E]  {_focused.GetPromptVerb()}  {_focused.GetDisplayName()}");
            }
            else if (IsHoldingItem)
            {
                ui.ShowPrompt($"[G]  Lascia  {_heldItem.GetDisplayName()}");
            }
            else
            {
                ui.HidePrompt();
            }
        }

        // ---------------------------------------------------------------- input

        private void HandleInput()
        {
            if (InteractPressed() && _focused != null && _focused.CanInteract(this))
            {
                _focused.Interact(this);
            }

            if (DropPressed() && IsHoldingItem)
            {
                Drop();
            }

            if (CancelPressed() && ui.IsInfoVisible)
            {
                CloseInfoPanel();
            }
        }

        private static bool InteractPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.E);
#endif
        }

        private static bool DropPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.G);
#endif
        }

        private static bool CancelPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        // ---------------------------------------------------------------- azioni

        public void PickUp(PickupItem item)
        {
            if (item == null || IsHoldingItem) return;

            _heldItem = item;
            item.OnPickedUp(holdPoint);

            // raccogliere qualcosa chiude un'eventuale scheda aperta
            CloseInfoPanel();
        }

        public void Drop()
        {
            if (_heldItem == null) return;

            Vector3 impulse = playerCamera.transform.forward * dropImpulse;
            _heldItem.OnDropped(impulse);
            _heldItem = null;
        }

        /// <summary>
        /// Apre la scheda dell'oggetto indicato, oppure la chiude se era gia'
        /// aperta sullo stesso oggetto (comportamento a interruttore).
        /// </summary>
        public void ToggleInfoPanel(ObservableObject target)
        {
            if (target == null) return;

            if (_readingNow == target && ui.IsInfoVisible)
            {
                CloseInfoPanel();
                return;
            }

            _readingNow = target;
            ui.ShowInfo(target.GetDisplayName(), target.GetDescription());
        }

        public void CloseInfoPanel()
        {
            _readingNow = null;
            ui.HideInfo();
        }

        // ---------------------------------------------------------------- setup automatico

        private void EnsureHoldPoint()
        {
            if (holdPoint != null) return;

            GameObject go = new GameObject("HoldPoint");
            go.transform.SetParent(playerCamera.transform, false);
            go.transform.localPosition = new Vector3(0.28f, holdHeight, holdDistance);
            go.transform.localRotation = Quaternion.identity;
            holdPoint = go.transform;
        }

        private void EnsureUI()
        {
            if (ui != null) return;

            ui = FindAnyObjectByType<InteractionUI>();

            if (ui == null)
            {
                GameObject go = new GameObject("InteractionUI");
                ui = go.AddComponent<InteractionUI>();
            }
        }

        // ---------------------------------------------------------------- debug

        private void OnDrawGizmosSelected()
        {
            Camera cam = playerCamera != null ? playerCamera : Camera.main;
            if (cam == null) return;

            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(cam.transform.position,
                            cam.transform.position + cam.transform.forward * interactRange);
        }
    }
}
