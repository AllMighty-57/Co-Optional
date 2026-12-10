using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class TwoPlayerWallTrigger : NetworkBehaviour
{
    [SerializeField] private NetworkObject m_deathWallPrefab;
    [SerializeField] private Transform m_wallSpawnPoint;
    [SerializeField] private Transform m_safeZoneStopPoint;
    [SerializeField] private float m_wallSpeed = 5f;

    private NetworkObject m_spawnedWall;

    private readonly HashSet<ulong> m_playersPassed = new();
    private bool m_wallSpawned;

    private void OnTriggerEnter(Collider other)
    {
        if (!IsServer || m_wallSpawned)
            return;

        NetworkObject playerObject =
            other.GetComponentInParent<NetworkObject>();

        if (playerObject == null || !playerObject.IsPlayerObject)
            return;

        m_playersPassed.Add(playerObject.OwnerClientId);

        if (m_playersPassed.Count >= 2)
        {
            SpawnDeathWall();
        }
    }

    private void SpawnDeathWall()
    {
        if (m_deathWallPrefab == null ||
        m_wallSpawnPoint == null ||
        m_safeZoneStopPoint == null)
        {
            Debug.LogError("Death wall references are missing.");
            return;
        }

        m_wallSpawned = true;

        m_spawnedWall = Instantiate(
            m_deathWallPrefab,
            m_wallSpawnPoint.position,
            m_wallSpawnPoint.rotation
        );

        m_spawnedWall.Spawn();

        DeathWallSweep sweep =
            m_spawnedWall.GetComponent<DeathWallSweep>();

        if (sweep != null)
        {
            sweep.InitializeServer(
                m_safeZoneStopPoint.position,
                m_wallSpeed
            );
        }
    }

    public void DespawnWallServer()
    {
        if (!IsServer || m_spawnedWall == null)
            return;

        if (m_spawnedWall.IsSpawned)
        {
            m_spawnedWall.Despawn(true);
        }

        m_spawnedWall = null;
        m_wallSpawned = false;
        m_playersPassed.Clear();
    }
}
