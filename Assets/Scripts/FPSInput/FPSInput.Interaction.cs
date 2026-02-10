using UnityEngine;

/// <summary>
/// Partial class for FPSInput: handles button/radio interaction, raycasting,
/// and tooltip display for interactable objects.
/// </summary>
public partial class FPSInput
{
    // ===================== INTERAZIONE BOTTONE =====================

    void HandleButtonInteraction()
    {
        // Se sto trasportando un oggetto, NON posso premere il bottone
        if (heldObj != null) return;

        // Determina se stiamo guardando un PedestalButton entro distanza massima
        GameObject lookedButton = RaycastButton();

        int is_radio = 0;
        bool is_draggable = false;
        // Evidenziazione o UI hint potrebbe andare qui (opzionale)
        if (lookedButton != null)
        {
            PedestalButton pb = lookedButton.GetComponentInParent<PedestalButton>(); 

            if (pb != null)
            {
                _is_showing_tooltip = true;
                if (_eDownBuffered)
                {
                    pb.Press();
                    // Non settiamo _buttonHeld perché il bottone gestisce la sua animazione
                }
            } else if (lookedButton.CompareTag("Draggable")){
                _is_showing_tooltip = true;
                is_draggable = true;
            } else {
                _is_showing_tooltip = false;
            }

            Radio radio = lookedButton.GetComponentInParent<Radio>();
            if (radio != null){
                if (_eDownBuffered) {
                    radio.TogglePlay();
                }
                _is_showing_tooltip = true;
                is_radio = radio.IsPlaying() ? 2 : 1;
            }
        } else {
            _is_showing_tooltip = false;
        }
        if (_is_showing_tooltip) {
            if (heldObj != null) Managers.GameMenu.ShowTooltip("Press E to release"); 
            else if (is_radio == 2) Managers.GameMenu.ShowTooltip("Press E to mute");
            else if (is_radio == 1) Managers.GameMenu.ShowTooltip("Press E to unmute");
            else if (is_draggable) Managers.GameMenu.ShowTooltip("Press E to pick up");
            else Managers.GameMenu.ShowTooltip("Press E to press button");
        } else {
            Managers.GameMenu.HideTooltip();
        }
        // PRESS (Momentary)

        // Il resto della logica hold/release non serve più per il PedestalButton
    }

    /// <summary>
    /// Raycasts to find an object that can be pressed
    /// </summary>
    GameObject RaycastButton()
    {
        if (!playerCamera) return null;

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        bool hitSomething = (buttonMask.value == 0)
            ? Physics.Raycast(ray, out RaycastHit hit, buttonMaxDistance)                             // nessun mask: colpisci tutto
            : Physics.Raycast(ray, out hit, buttonMaxDistance, buttonMask);                           // con mask: solo layer selezionati

        if (!hitSomething) return null;

        // Cerchiamo un PedestalButton direttamente o nei genitori
        //var button = hit.collider.GetComponentInParent<PedestalButton>();
        var gameObject = hit.collider.gameObject;
        return gameObject;
    }
}
