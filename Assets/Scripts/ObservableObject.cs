using UnityEngine;

namespace JapaneseGarden
{
    /// <summary>
    /// Oggetto dell'ambiente che il giocatore puo' osservare per leggerne
    /// nome e descrizione (dojo, ponte, lanterna, albero di ciliegio...).
    ///
    /// Non fa nulla di fisico: si limita a fornire il testo al PlayerInteractor,
    /// che lo mostra a schermo. Basta aggiungerlo a un GameObject dotato di
    /// Collider e compilare i due campi nell'Inspector.
    /// </summary>
    public class ObservableObject : MonoBehaviour, IInteractable
    {
        [Header("Contenuto informativo")]
        [Tooltip("Nome mostrato nel prompt e come titolo del pannello")]
        [SerializeField] private string displayName = "Oggetto";

        [Tooltip("Descrizione estesa mostrata nel pannello informativo")]
        [SerializeField, TextArea(3, 8)]
        private string description = "Descrizione da compilare.";

        [Header("Opzioni")]
        [Tooltip("Verbo mostrato nel prompt di interazione")]
        [SerializeField] private string promptVerb = "Osserva";

        public string GetDisplayName() => displayName;

        public string GetDescription() => description;

        public string GetPromptVerb() => promptVerb;

        // un oggetto da osservare e' sempre disponibile
        public bool CanInteract(PlayerInteractor interactor) => true;

        public void Interact(PlayerInteractor interactor)
        {
            // il pannello funziona a interruttore: se sto gia' leggendo questo
            // oggetto lo chiudo, altrimenti lo apro
            interactor.ToggleInfoPanel(this);
        }

#if UNITY_EDITOR
        /// <summary>
        /// Alla prima aggiunta del componente precompila il nome con quello
        /// del GameObject, cosi' non resta mai "Oggetto" per dimenticanza.
        /// </summary>
        private void Reset()
        {
            displayName = gameObject.name;
        }
#endif
    }
}
