using UnityEngine;

/// <summary>
/// Trasformazioni geometriche stabilizzate per il teletrasporto e il clipping.
///
/// Problema di fondo: in Unity, quando un portale è figlio di un oggetto con scala
/// non uniforme (es. un pavimento scalato 10x1x10), la matrice di trasformazione
/// del portale eredita uno "shear" (deformazione) che distorce le coordinate locali.
///
/// Soluzione: usiamo rotazioni "stabilizzate" che ignorano la scala della gerarchia.
/// Per i portali a pavimento/soffitto (con normale quasi verticale), il vettore Right
/// viene proiettato sul piano orizzontale per evitare distorsioni trapezoidali.
///
/// Queste funzioni sono usate da:
///   - Render() per calcolare la posizione della camera ricorsiva
///   - PlayerTeleportStrategy / PropTeleportStrategy per il teletrasporto
///   - Il sistema di collisione per l'ellipse check
/// </summary>
public partial class PortalLogic
{
    // ──────────────────────────────────────────────
    //  Stato del portale
    // ──────────────────────────────────────────────

    public void EnablePortal(bool b)
    {
        _isActive = b;
        if (_isActive && _otherPortal != null)
        {
            _otherPortal.GetComponent<PortalLogic>().ResetSurfaceMaterial();
        }
    }

    public bool IsActive()
    {
        return _isActive;
    }

    /// <summary>
    /// Quanto è inclinato il portale rispetto alla verticale.
    /// Dot = 0 → portale su muro verticale, |Dot| = 1 → portale su pavimento/soffitto.
    /// </summary>
    public float GetPortalTilt()
    {
        return Vector3.Dot(transform.forward, Vector3.up);
    }

    // ──────────────────────────────────────────────
    //  Matrici stabilizzate (senza shear dalla gerarchia)
    // ──────────────────────────────────────────────

    /// <summary>
    /// Matrice TRS con posizione del portale, rotazione stabilizzata e scala unitaria.
    /// Usata nel rendering per posizionare la camera senza distorsioni.
    /// </summary>
    public Matrix4x4 GetStabilizedMatrix()
    {
        return Matrix4x4.TRS(transform.position, GetStabilizedRotation(), Vector3.one);
    }

    /// <summary>
    /// Inversa della matrice stabilizzata.
    /// Usata per trasformare punti dallo spazio mondo allo spazio locale del portale.
    /// </summary>
    public Matrix4x4 GetStabilizedInverseMatrix()
    {
        return Matrix4x4.TRS(transform.position, GetStabilizedRotation(), Vector3.one).inverse;
    }

    /// <summary>
    /// Calcola la rotazione "stabilizzata" del portale.
    ///
    /// Per portali su muri (normale orizzontale): restituisce semplicemente transform.rotation.
    ///
    /// Per portali a pavimento/soffitto (dot(forward, up) > 0.9):
    /// il vettore Right viene proiettato sul piano orizzontale (y=0) e normalizzato,
    /// poi Up viene ricalcolato come Cross(Forward, Right).
    /// Questo rimuove i micro-tilti che causerebbero un'intersezione trapezoidale
    /// con il pavimento durante il clipping.
    /// </summary>
    public Quaternion GetStabilizedRotation()
    {
        Transform t = transform;
        
        Vector3 surfForward = t.forward;
        Vector3 surfRight = t.right;
        
        // Portale quasi verticale (pavimento o soffitto)?
        if (Mathf.Abs(Vector3.Dot(surfForward, Vector3.up)) > VERTICAL_PORTAL_DOT_THRESHOLD)
        {
             // Proietta Right sul piano XZ (rimuovi la componente Y)
             surfRight.y = 0;
             surfRight.Normalize();
             
             // Ricalcola Up dal prodotto vettoriale.
             // Unity è Left-Handed: Z × X = Y → Up = Cross(Forward, Right)
             Vector3 surfUp = Vector3.Cross(surfForward, surfRight);
             
             return Quaternion.LookRotation(surfForward, surfUp);
        }
        
        return t.rotation;
    }

    // ──────────────────────────────────────────────
    //  Trasformazioni punto/direzione (stabilizzate)
    // ──────────────────────────────────────────────
    //
    // Queste funzioni equivalgono a Transform.InverseTransformPoint / TransformPoint
    // ma usano la rotazione stabilizzata invece di quella della gerarchia.
    // Formula:  P_local = Rot⁻¹ * (P_world − P_origin)
    //           P_world = P_origin + Rot * P_local

    public static Vector3 InverseTransformPointStabilized(PortalLogic portal, Vector3 worldPos)
    {
        Vector3 localPos = worldPos - portal.transform.position;
        return Quaternion.Inverse(portal.GetStabilizedRotation()) * localPos;
    }

    public static Vector3 TransformPointStabilized(PortalLogic portal, Vector3 localPos)
    {
        return portal.transform.position + (portal.GetStabilizedRotation() * localPos);
    }

    public static Vector3 InverseTransformDirectionStabilized(PortalLogic portal, Vector3 worldDir)
    {
        return Quaternion.Inverse(portal.GetStabilizedRotation()) * worldDir;
    }

    public static Vector3 TransformDirectionStabilized(PortalLogic portal, Vector3 localDir)
    {
        return portal.GetStabilizedRotation() * localDir;
    }

    // ──────────────────────────────────────────────
    //  Trasformazioni unscaled (senza scala dalla gerarchia)
    // ──────────────────────────────────────────────
    //
    // Versione semplificata che usa direttamente transform.rotation (non stabilizzata)
    // ma ignora la scala. Utile per oggetti non-portale che hanno genitori scalati.
    //
    // Equivalenti a:
    //   Matrix4x4.TRS(t.position, t.rotation, Vector3.one).MultiplyPoint3x4(pos)
    //   Matrix4x4.TRS(t.position, t.rotation, Vector3.one).inverse.MultiplyPoint3x4(pos)

    public static Vector3 InverseTransformPointUnscaled(Transform t, Vector3 worldPos)
    {
        Vector3 localPos = worldPos - t.position;
        return Quaternion.Inverse(t.rotation) * localPos;
    }

    public static Vector3 TransformPointUnscaled(Transform t, Vector3 localPos)
    {
        return t.position + (t.rotation * localPos);
    }

    public static Vector3 InverseTransformDirectionUnscaled(Transform t, Vector3 worldDir)
    {
        return Quaternion.Inverse(t.rotation) * worldDir;
    }

    public static Vector3 TransformDirectionUnscaled(Transform t, Vector3 localDir)
    {
        return t.rotation * localDir;
    }
}
