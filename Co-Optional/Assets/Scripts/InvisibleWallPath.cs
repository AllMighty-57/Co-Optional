using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;


[RequireComponent(typeof(Collider))]
public class InvisibleWallPath : MonoBehaviour
{
    [Header("Path Visual")]
    [SerializeField] private Transform hiddenPathRoot;
    [SerializeField] private Color revealedColor = Color.green;

    private Renderer[] pathRenderers;
    private readonly HashSet<Collider> localPlayerColliders = new();

    private bool pathRevealed;

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;

        // Includes inactive child objects.
        pathRenderers =
            hiddenPathRoot.GetComponentsInChildren<Renderer>(true);

        SetPathVisible(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        NetworkObject playerObject =
            other.GetComponentInParent<NetworkObject>();

        if (playerObject == null || !playerObject.IsOwner)
            return;

        localPlayerColliders.Add(other);
    }

    private void OnTriggerExit(Collider other)
    {
        NetworkObject playerObject =
            other.GetComponentInParent<NetworkObject>();

        if (playerObject == null || !playerObject.IsOwner)
            return;

        localPlayerColliders.Remove(other);

        if (localPlayerColliders.Count == 0)
        {
            TogglePath();
        }
    }

    private void TogglePath()
    {
        pathRevealed = !pathRevealed;
        SetPathVisible(pathRevealed);
    }

    private void SetPathVisible(bool visible)
    {
        foreach (Renderer pathRenderer in pathRenderers)
        {
            if (pathRenderer == null)
                continue;

            pathRenderer.enabled = visible;

            if (visible)
            {
                // Creates a material instance for this client.
                pathRenderer.material.color = revealedColor;
            }
            else
            {
                pathRenderer.material.color = Color.white;
            }
        }
    }
}
