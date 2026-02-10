using UnityEngine;

// Morte, stop e respawn del player.
public partial class FPSInput
{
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
