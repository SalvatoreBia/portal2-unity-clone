using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Animator))]
public class PedestalButton : MonoBehaviour
{
    private Animator anim;
    private bool isHeld;

    [SerializeField]
    [Tooltip("Minimum time (seconds) to keep the 'held' animator state so the press animation has time to start.")]
    private float minHoldDuration = 0.1f;

    // time when Press() was last called
    private float pressTime;
    // coroutine used to delay releasing the animator state when release is too fast
    private Coroutine releaseCoroutine;

    [SerializeField]
    [Tooltip("Drag the GameObject (or its CubeGenerator component) here to trigger generation when pressed.")]
    private CubeGenerator cubeGenerator;

    void Awake()
    {
        anim = GetComponent<Animator>();
    }

    public void Press()
    {
        if (isHeld)
            return;

        // mark as held by input
        isHeld = true;

        // if there was a pending delayed release, cancel it because we pressed again
        if (releaseCoroutine != null)
        {
            StopCoroutine(releaseCoroutine);
            releaseCoroutine = null;
        }

        // record press time and set animator state
        pressTime = Time.time;
        anim.SetBool("held", true);
        Debug.Log($"{name}: Press()");

        // Trigger generation on the assigned CubeGenerator (if any)
        if (cubeGenerator != null)
        {
            cubeGenerator.GenerateCube();
        }
    }

    public void StopPress()
    {
        if (!isHeld)
            return;

        // mark input as released
        isHeld = false;

        // ensure the animator stays in 'held' state for at least minHoldDuration
        float elapsed = Time.time - pressTime;
        if (elapsed >= minHoldDuration)
        {
            // enough time passed: release immediately
            anim.SetBool("held", false);
            if (releaseCoroutine != null)
            {
                StopCoroutine(releaseCoroutine);
                releaseCoroutine = null;
            }
        }
        else
        {
            // schedule a delayed release to guarantee the animation had time to start
            if (releaseCoroutine != null)
            {
                StopCoroutine(releaseCoroutine);
                releaseCoroutine = null;
            }

            // local coroutine keeps the class API simpler (no extra private methods)
            IEnumerator ReleaseAfter(float wait)
            {
                yield return new WaitForSeconds(wait);
                anim.SetBool("held", false);
                releaseCoroutine = null;
            }

            releaseCoroutine = StartCoroutine(ReleaseAfter(minHoldDuration - elapsed));
        }

        Debug.Log($"{name}: StopPress()");
    }
}
