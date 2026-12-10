using System;
using System.Collections;
using UnityEngine;

public class PathFlicker : MonoBehaviour
{
    [Header("Flicker Settings")]
    [SerializeField] private Color flickerColor = Color.green;
    [SerializeField] private Color hiddenColor = Color.white;
    [SerializeField] private float visibleDuration = 0.5f;
    [SerializeField] private float waitBetweenFlickers = 3f;


    private Renderer[] pathRenderers;
    private Coroutine flickerRoutine;
    
    public bool IsGloballyVisible { get; private set; }

    private void Awake()
    {
        // Finds renderers on this root and all of its children.
        pathRenderers =
            GetComponentsInChildren<Renderer>(true);

        if (pathRenderers.Length == 0)
        {
            Debug.LogWarning(
                $"No renderers were found under {name}.",
                this
            );
        }

        
    }

    public void BeginFlickering()
    {
        if (IsGloballyVisible)
            return;

        IsGloballyVisible = true;
        flickerRoutine = StartCoroutine(FlickerRoutine());
    }

    private IEnumerator FlickerRoutine()
    {
        while (IsGloballyVisible)
        {
            // Reveal the entire path.
            SetPathColor(flickerColor);

            yield return new WaitForSeconds(visibleDuration);

            // Hide the entire path.
            SetPathColor(hiddenColor);

            // Wait before revealing it again.
            yield return new WaitForSeconds(waitBetweenFlickers);
        }
    }

    private void SetPathColor(Color color)
    {
        foreach (Renderer pathRenderer in pathRenderers)
        {
            if (pathRenderer != null)
                pathRenderer.material.color = color;
        }
    }
}
