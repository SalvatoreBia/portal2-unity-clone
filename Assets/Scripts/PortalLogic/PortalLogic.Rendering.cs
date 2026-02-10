using UnityEngine;

/// <summary>
/// Pipeline di rendering ricorsivo del portale.
///
/// Come funziona il rendering dei portali in stile Valve:
/// Ogni portale ha una Camera figlia che renderizza su una RenderTexture.
/// Questa texture viene applicata alla Surface dell'ALTRO portale, creando
/// l'illusione del "buco" nello spazio.
///
/// Il rendering è ricorsivo (recursionLimit passate): ad ogni passata
/// la camera viene posizionata come se il giocatore guardasse "attraverso"
/// N portali in sequenza, producendo l'effetto corridoio infinito.
///
/// Oblique Clip Plane: il near-plane della camera viene deformato (obliquo)
/// in modo che coincida esattamente col piano del portale, così la geometria
/// che sta "davanti" al portale non viene renderizzata.
/// </summary>
public partial class PortalLogic
{
    public void Render()
    {
        if (_otherPortal == null) return;
        if (!_isActive) return;
        if (_camera == null) return;

        // Se la risoluzione dello schermo è cambiata, ricrea la RenderTexture
        if (renderTexture == null || renderTexture.width != Screen.width || renderTexture.height != Screen.height)
        {
            if (renderTexture != null) renderTexture.Release();
            renderTexture = new RenderTexture(Screen.width, Screen.height, 24);
            _camera.targetTexture = renderTexture;
            if (_otherPortalMaterial != null)
            {
                _otherPortalMaterial.SetTexture("_MainTex", renderTexture);
                _otherPortalMaterial.SetInt("displayMask", 1);
            }
        }

        if (!Camera.main) return;
        Transform mainCamTransform = Camera.main.transform;
        
        // Setup di base
        Matrix4x4 baseProjection = Camera.main.projectionMatrix;
        _camera.projectionMatrix = baseProjection;
        
        // Copia la culling mask dalla camera principale, ma assicurati che il Player sia visibile
        _camera.cullingMask = Camera.main.cullingMask;
        int playerLayer = LayerMask.NameToLayer("Player");
        if (playerLayer != -1)
        {
            _camera.cullingMask |= (1 << playerLayer);
        }

        int clonedPlayerLayer = LayerMask.NameToLayer("ClonedPlayer");
        if (clonedPlayerLayer != -1)
        {
            _camera.cullingMask &= ~(1 << clonedPlayerLayer);
        }
        
        Matrix4x4 localToWorldMatrix = mainCamTransform.localToWorldMatrix;
        Vector3[] renderPositions = new Vector3[recursionLimit];
        Quaternion[] renderRotations = new Quaternion[recursionLimit];

        int startIndex = 0;

        // ── Calcolo delle trasformazioni ricorsive ──
        // Ad ogni iterazione, la matrice della camera viene trasformata "attraverso" la coppia
        // di portali: dal portale di ingresso (other) al portale di uscita (this), con una
        // rotazione di 180° perché il giocatore esce guardando nella direzione opposta.
        //
        // La formula è: M_new = Exit * Flip(180°) * Entry⁻¹ * M_camera
        // dove Exit = GetStabilizedMatrix() di questo portale,
        //      Entry⁻¹ = GetStabilizedInverseMatrix() del portale collegato.
        //
        // Usiamo le matrici "stabilizzate" (senza shear dalla gerarchia) per evitare
        // distorsioni trapezoidali, soprattutto sui portali a pavimento/soffitto.
        for (int i = 0; i < recursionLimit; i++)
        {
            Matrix4x4 destMatrix = GetStabilizedMatrix();
            
            PortalLogic otherLogicMat = _otherPortal.GetComponent<PortalLogic>();
            Matrix4x4 srcInverseMatrix = (otherLogicMat != null) ? otherLogicMat.GetStabilizedInverseMatrix() : _otherPortal.transform.worldToLocalMatrix;
            
            localToWorldMatrix = destMatrix * Matrix4x4.Rotate(Quaternion.Euler(0, 180, 0)) * srcInverseMatrix * localToWorldMatrix;
            
            int renderOrderIndex = recursionLimit - i - 1;
            renderPositions[renderOrderIndex] = localToWorldMatrix.GetColumn(3);
            renderRotations[renderOrderIndex] = localToWorldMatrix.rotation;
        }

        // Nascondi la superficie di questo portale perché la camera deve vedere "attraverso"
        var initialShadowMode = screenRenderer.shadowCastingMode;
        screenRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        
        // Nascondi la superficie del portale collegato per il primo frame (il più profondo);
        // verrà riaccesa al primo passo del loop, così le passate successive la "vedono"
        if (_otherPortalMaterial != null) _otherPortalMaterial.SetInt("displayMask", 0);

        // Nascondi il frame dell'altro portale per evitare di vedere il retro della cornice
        PortalLogic otherLogic = _otherPortal.GetComponent<PortalLogic>();
        if (otherLogic != null) otherLogic.SetFrameActive(false);

        try
        {
            for (int i = startIndex; i < recursionLimit; i++)
            {
                // Controllo di sicurezza: posizioni NaN o Infinity indicano matrici degenerate
                if (float.IsNaN(renderPositions[i].x) || float.IsInfinity(renderPositions[i].x))
                {
                   continue;
                }
    
                _camera.transform.SetPositionAndRotation(renderPositions[i], renderRotations[i]);
                
                if (_otherPortalMaterial != null && i == startIndex)
                {
                    _otherPortalMaterial.SetInt("displayMask", 1);
                }
    
                SetupObliqueClipPlane(_camera, baseProjection);
                _camera.Render();
            }
        }
        finally
        {
            if (otherLogic != null) otherLogic.SetFrameActive(true);
        }

        // Ripristina shadow mode
        screenRenderer.shadowCastingMode = initialShadowMode;
    }

    // ──────────────────────────────────────────────
    //  Oblique Near-Clip Plane
    // ──────────────────────────────────────────────
    //
    // Il near-plane della camera viene "piegato" per coincidere col piano del portale:
    // tutto ciò che sta fra la camera e il portale (es. il muro) viene clippato.
    // Questo è l'approccio standard usato anche da Valve in Portal (2007).
    //
    // Se la camera è troppo vicina al piano, Unity riesce a calcolare il piano obliquo
    // autonomamente con CalculateObliqueMatrix(); altrimenti applichiamo la formula
    // manuale (metodo statico CalculateObliqueMatrix).

    void SetupObliqueClipPlane(Camera cam, Matrix4x4 baseProjection)
    {
        cam.projectionMatrix = baseProjection;

        Vector3 portalPos = transform.position;
        Vector3 portalNormal = transform.forward;
        
        // Calcola il piano in camera-space
        Vector4 cameraSpaceClipPlane = CameraSpacePlane(cam, portalPos, portalNormal, 1.0f);
        
        // La distanza dal piano all'origine (la camera in camera-space è a (0,0,0))
        // corrisponde a -w del vettore del piano (equazione Ax + By + Cz + D = 0).
        float camSpaceDst = -cameraSpaceClipPlane.w;
        
        if (Mathf.Abs(camSpaceDst) > nearClipLimit)
        {
            cam.projectionMatrix = cam.CalculateObliqueMatrix(cameraSpaceClipPlane);
        }
    }

    /// <summary>
    /// Converte un piano (punto + normale) dallo spazio mondo allo spazio camera.
    /// Il risultato è un Vector4 (A, B, C, D) dell'equazione del piano.
    /// </summary>
    static Vector4 CameraSpacePlane(Camera cam, Vector3 pos, Vector3 normal, float sideSign)
    {
        // Offset minimo nella direzione della normale per evitare Z-fighting con la cornice
        Vector3 offsetPos = pos + normal * CLIP_PLANE_OFFSET;
        Matrix4x4 m = cam.worldToCameraMatrix;
        Vector3 cpos = m.MultiplyPoint(offsetPos);
        Vector3 cnormal = m.MultiplyVector(normal).normalized * sideSign;
        return new Vector4(cnormal.x, cnormal.y, cnormal.z, -Vector3.Dot(cpos, cnormal));
    }

    /// <summary>
    /// Modifica la matrice di proiezione per usare un piano di clipping obliquo.
    /// Formula classica da Eric Lengyel ("Oblique View Frustum Depth Projection and Clipping", 2005).
    /// </summary>
    static void CalculateObliqueMatrix(ref Matrix4x4 projection, Vector4 clipPlane)
    {
        Vector4 q = projection.inverse * new Vector4(
            Sgn(clipPlane.x),
            Sgn(clipPlane.y),
            1.0f,
            1.0f
        );
        Vector4 c = clipPlane * (2.0f / (Vector4.Dot(clipPlane, q)));

        projection[2]  = c.x - projection[3];
        projection[6]  = c.y - projection[7];
        projection[10] = c.z - projection[11];
        projection[14] = c.w - projection[15];
    }

    private static float Sgn(float a)
    {
        if (a > 0.0f) return 1.0f;
        if (a < 0.0f) return -1.0f;
        return 0.0f;
    }
}
