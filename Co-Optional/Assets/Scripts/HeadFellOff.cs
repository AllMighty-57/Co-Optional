using System;
using Unity.Netcode;
using UnityEngine;

public class HeadFellOff : NetworkBehaviour
{
    
    [SerializeField] private float m_fallHeight = -15f;

    private bool m_isResetting;
    private Transform m_returnPoint;

    

    private void Update()
    {
        if (!IsServer || m_isResetting)
            return;

        if (transform.position.y <= m_fallHeight)
        {
            ResetHead();
        }
    }

    private void ResetHead()
    {
        GameManager gameManager =
            FindFirstObjectByType<GameManager>();
        
        if (gameManager != null) 
        {
            m_returnPoint = gameManager.m_headSpawnPoint;
        }

        if (m_returnPoint == null)
        {
            Debug.LogError("Head return point has not been assigned.");
            return;
        }

        m_isResetting = true;

        transform.SetPositionAndRotation(
            m_returnPoint.position,
            m_returnPoint.rotation
        );

        Rigidbody rb = GetComponent<Rigidbody>();

        if (rb != null)
        {
            rb.isKinematic = false;
            rb.useGravity = true;
            rb.detectCollisions = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }


        ResetHeadClientRpc(
            m_returnPoint.position,
            m_returnPoint.rotation
        );

        m_isResetting = false;
    }

    [Rpc(SendTo.Everyone)]
    private void ResetHeadClientRpc(Vector3 position, Quaternion rotation)
    {
        transform.SetPositionAndRotation(position, rotation);
        
    }

}
