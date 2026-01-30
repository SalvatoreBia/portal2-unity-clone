using UnityEngine;
using System.Collections;

public class ShrinkAndDestroy : MonoBehaviour
{
    public float DelayBeforeShrink = 0.5f;
    public float ShrinkDuration = 1.0f;

    private void Start()
    {
        StartCoroutine(ShrinkRoutine());
    }

    private IEnumerator ShrinkRoutine()
    {
        // Sustain full size for a bit
        yield return new WaitForSeconds(DelayBeforeShrink);

        Vector3 originalScale = transform.localScale;
        float timer = 0f;

        while (timer < ShrinkDuration)
        {
            timer += Time.deltaTime;
            float progress = timer / ShrinkDuration;
            transform.localScale = Vector3.Lerp(originalScale, Vector3.zero, progress);
            yield return null;
        }

        transform.localScale = Vector3.zero;
        Destroy(gameObject);
    }
}
