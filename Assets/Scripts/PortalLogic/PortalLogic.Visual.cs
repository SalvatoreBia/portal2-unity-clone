using UnityEngine;

/// <summary>
/// Gestione dell'aspetto visivo del portale: materiale della superficie (il "buco")
/// e del frame (la cornice illuminata). Il colore viene assegnato da PortalShooting
/// al momento della creazione tramite AssignColor().
/// </summary>
public partial class PortalLogic
{
    public void ResetSurfaceMaterial()
    {
        _surface.GetComponent<Renderer>().material = _portalMaterial;
    }

    public void AssignColor(Material m)
    {
        var renderer = _frame.GetComponent<Renderer>();
        if (_otherPortal == null)
        {
            _portalMaterial = _surface.GetComponent<Renderer>().material;
            _surface.GetComponent<Renderer>().material = m;
        }
        if (renderer == null)
        {
            Debug.LogWarning("Portal frame has no Renderer!", this);
            return;
        }
        renderer.material = m;
    }

    public void SetFrameActive(bool active)
    {
        if (_frame != null)
        {
            // Disabilita TUTTI i renderer nella gerarchia del frame (il frame è un prefab con figli)
            foreach (var r in _frame.GetComponentsInChildren<Renderer>(true))
            {
                r.enabled = active;
            }
        }
    }

    public Material GetSurfaceMaterial()
    {
        if (_surface == null)
        {
            Debug.LogWarning("Portal surface is not assigned!", this);
            return null;
        }

        var renderer = _surface.GetComponent<Renderer>();
        if (renderer == null)
        {
            Debug.LogWarning("Portal surface has no Renderer component!", this);
            return null;
        }

        return renderer.material;
    }
}
