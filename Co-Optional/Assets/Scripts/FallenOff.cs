using System;
using Unity.Netcode;
using UnityEngine;

public class FallenOff : NetworkBehaviour
{
    [SerializeField] private Transform objectToWatch;
    [SerializeField] private float fallHeight = -15f;

    public bool HasFallen { get; private set; }
    public event Action OnFallen;

    private void Awake()
    {
        if (objectToWatch == null)
            objectToWatch = transform;
    }

    private void Update()
    {
        // Only the server decides when a player has died.
        if (!IsServer || HasFallen)
            return;

        if (objectToWatch.position.y <= fallHeight)
        {
            HasFallen = true;
            OnFallen?.Invoke();
        }
    }
}