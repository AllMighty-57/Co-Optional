using System.Collections;
using UnityEngine;

public class PathFlicker : MonoBehaviour
{
    [SerializeField] private Transform pathRoot;
    [SerializeField] private Color flickerColor = Color.green;
    [SerializeField] private Color hiddenColor = Color.white;
    [SerializeField] private float flickerSpeed = 2f;
    [SerializeField] private float minimumBrightness = 0.35f;

    private Renderer[] pathRenderers;
    private Coroutine flickerRoutine;
    private bool flickering;

    private void Awake()
    {
        pathRenderers =
            pathRoot.GetComponentsInChildren<Renderer>(true);
    }

    public void BeginFlickering()
    {
        if (flickering)
            return;

        flickering = true;
        flickerRoutine = StartCoroutine(FlickerRoutine());
    }

    private IEnumerator FlickerRoutine()
    {
        while (flickering)
        {
            float brightness =
                Mathf.Lerp(
                    minimumBrightness,
                    1f,
                    (Mathf.Sin(Time.time * flickerSpeed) + 1f) / 2f
                );

            Color currentColor = Color.Lerp(
                hiddenColor,
                flickerColor,
                brightness
            );

            foreach (Renderer pathRenderer in pathRenderers)
            {
                if (pathRenderer == null)
                    continue;

                // Creates a material instance local to this client.
                pathRenderer.material.color = currentColor;
            }

            yield return null;
        }
    }

}
