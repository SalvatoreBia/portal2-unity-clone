using UnityEngine;

/// <summary>
/// Partial class for FPSInput: handles player death/stop and resume logic,
/// camera position adjustments, and MouseLook toggling.
/// </summary>
public partial class FPSInput
{
    // ===================== DEAD/RESUME =====================

    public void Stop()
    {
        Debug.LogError($"[FPS_INPUT_STOP] Player Stop() called! This disables player input. Stack trace: {System.Environment.StackTrace}");
        DropObject();
        _dead = true;

        Vector3 newLocalCamPos = new Vector3(
            playerCamera.transform.localPosition.x,
            CAMERA_DEAD_Y,
            playerCamera.transform.localPosition.z
        );

        playerCamera.transform.localPosition = newLocalCamPos;

        MouseLook[] mls = GetComponentsInChildren<MouseLook>();
        foreach (MouseLook comp in mls) comp.Stop();
    }

    void Resume()
    {
        Vector3 newLocalCamPos = new Vector3(
            playerCamera.transform.localPosition.x,
            CAMERA_ALIVE_Y,
            playerCamera.transform.localPosition.z
        );

        playerCamera.transform.localPosition = newLocalCamPos;
        _dead = false;

        MouseLook[] mls = GetComponentsInChildren<MouseLook>();
        foreach (MouseLook comp in mls) comp.Resume();
    }
}
