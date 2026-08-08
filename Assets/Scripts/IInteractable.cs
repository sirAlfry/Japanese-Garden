namespace JapaneseGarden
{
    /// <summary>
    /// Contratto comune a tutto cio' con cui il giocatore puo' interagire.
    /// L'equivalente C# della BPI_Interactable pensata per Unreal.
    ///
    /// Il PlayerInteractor non sa (ne' gli interessa) se sta guardando una katana
    /// o una lanterna: chiede solo nome, descrizione e verbo del prompt, poi chiama
    /// Interact(). Aggiungere un nuovo tipo di oggetto interagibile significa
    /// scrivere una nuova classe che implementa questa interfaccia, senza toccare
    /// una riga del codice del giocatore.
    /// </summary>
    public interface IInteractable
    {
        /// <summary>Nome mostrato nel prompt e nel pannello informativo.</summary>
        string GetDisplayName();

        /// <summary>Testo descrittivo esteso, mostrato nel pannello.</summary>
        string GetDescription();

        /// <summary>Verbo del prompt a schermo: "Raccogli", "Osserva", ...</summary>
        string GetPromptVerb();

        /// <summary>Puo' essere interagito adesso? (es. oggetto gia' in mano)</summary>
        bool CanInteract(PlayerInteractor interactor);

        /// <summary>Azione eseguita alla pressione del tasto di interazione.</summary>
        void Interact(PlayerInteractor interactor);
    }
}
