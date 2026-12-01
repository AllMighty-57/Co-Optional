using UnityEngine;
using Unity.Netcode;
using System;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using Unity.VisualScripting;

public class GameManager : NetworkBehaviour
{
    [SerializeField]
    private GameObject m_playerPrefab;

    [SerializeField]
    private GameObject m_playerHeadPrefab;
    [SerializeField]
    private Transform m_headSpawnPoint;

    [SerializeField]
    private EndGoalReached m_endGoal1;
    [SerializeField]
    private EndGoalReached m_endGoal2;

    [SerializeField]
    private FallenOff HasFallenOff;


    [SerializeField]
    private GameObject m_permButton;

    [SerializeField]
    private Transform m_permButtonSpawn;

    private bool m_winTriggered; 
    private bool potentialSoftlock1;


    override public void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        if (!IsServer)
            return;
        NetworkManager.OnClientConnectedCallback += SpawnPlayer;
        NetworkManager.SceneManager.OnLoadEventCompleted += HandleSceneLoadCompleted;

        m_endGoal1.OnGoalStateChanged += CheckWinCondition;
        m_endGoal2.OnGoalStateChanged += CheckWinCondition;

    }

    private void AntiSoftlockProtocolV1()
    {
        if (!IsServer || potentialSoftlock1)
            return;

        if (HasFallenOff.HasFallen)
        {
            potentialSoftlock1 = true;
            m_permButton.transform.SetPositionAndRotation(
                m_permButtonSpawn.position,
                m_permButtonSpawn.rotation
            );
        }
    }

    private void CheckWinCondition()
    {
        if (!IsServer || m_winTriggered)
            return;

        if (m_endGoal1.IsGoalReached && m_endGoal2.IsGoalReached)
        {
            m_winTriggered = true;

            NetworkManager.SceneManager.LoadScene(
                SceneManager.GetActiveScene().name,
                LoadSceneMode.Single);
        }
    }
    private void Update()
    {
        AntiSoftlockProtocolV1();
    }

    private void HandleSceneLoadCompleted(string sceneName, 
        LoadSceneMode loadSceneMode, List<ulong> clientsCompleted, List<ulong> clientsTimedOut)
    {
        foreach(ulong clientId in clientsCompleted)
        {
            SpawnPlayer(clientId);
        }
    }

    override public void OnNetworkDespawn()
    {
        if (IsServer)
        {
            NetworkManager.OnClientConnectedCallback -= SpawnPlayer; 
            NetworkManager.SceneManager.OnLoadEventCompleted -= HandleSceneLoadCompleted;

            m_endGoal1.OnGoalStateChanged -= CheckWinCondition;
            m_endGoal2.OnGoalStateChanged -= CheckWinCondition;

        }

        base.OnNetworkDespawn();
    }

    private void SpawnPlayer(ulong clientID)
    {
        if (NetworkManager.ConnectedClients[clientID].PlayerObject != null)
            return;
        GameObject player = Instantiate(m_playerPrefab);
        player.GetComponent<NetworkObject>().SpawnAsPlayerObject(clientID, true);
    }

    public void SpawnHead()
    {
        if (!IsServer || m_playerHeadPrefab == null)
            return;

        if (m_headSpawnPoint == null)
        {
            Debug.LogError("Head spawn point has not been assigned.");
            return;
        }

        GameObject head = Instantiate(
            m_playerHeadPrefab,
            m_headSpawnPoint.position,
            m_headSpawnPoint.rotation
        );

        NetworkObject networkObject =
            head.GetComponent<NetworkObject>();

        if (networkObject == null)
        {
            Debug.LogError("The player head prefab needs a NetworkObject.");
            Destroy(head);
            return;
        }

        networkObject.Spawn(true);
    }
}
