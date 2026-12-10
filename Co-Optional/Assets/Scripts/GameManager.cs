using JetBrains.Annotations;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using static UnityEngine.LowLevelPhysics2D.PhysicsLayers;

public class GameManager : NetworkBehaviour
{
    [SerializeField]
    private GameObject m_playerPrefab;

    [SerializeField]
    private GameObject m_playerHeadPrefab;
    
    public Transform m_headSpawnPoint;

    [SerializeField]
    private EndGoalReached m_endGoal1;
    [SerializeField]
    private EndGoalReached m_endGoal2;

    [SerializeField]
    private FallenOff HasFallenOff;

    [SerializeField]
    private Transform m_overviewCameraPoint;


    [SerializeField]
    private GameObject[] m_permButtons;

    [SerializeField]
    private Transform[] m_permButtonSpawnPoints;

    private NetworkVariable<bool> m_permButtonsVisible =
    new NetworkVariable<bool>(
        false,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );


    [Header("Lose Screen")]
    [SerializeField]
    private GameObject m_loseScreen;

    [Header("Grayscale Renderer Feature")]
    [SerializeField]
    private UniversalRendererData m_rendererData;

    [SerializeField]
    private string m_grayscaleFeatureName = "Grayscale Full Screen Pass";

    private ScriptableRendererFeature m_grayscaleFeature;

    [SerializeField]
    private float m_restartDelay = 2f;

    private bool m_winTriggered;
    private bool m_loseTriggered;
    private bool potentialSoftlock;
    private readonly HashSet<ulong> m_deadPlayers = new();

    [SerializeField]
    private TwoPlayerWallTrigger m_twoPlayerWallTrigger;

    private void FindGrayscaleFeature()
    {
        if (m_rendererData == null)
        {
            Debug.LogError("Renderer Data has not been assigned.");
            return;
        }

        foreach (ScriptableRendererFeature feature in m_rendererData.rendererFeatures)
        {
            if (feature != null && feature.name == m_grayscaleFeatureName)
            {
                m_grayscaleFeature = feature;
                m_grayscaleFeature.SetActive(false);
                return;
            }
        }

        Debug.LogError(
            $"Could not find renderer feature named '{m_grayscaleFeatureName}'.");
    }
    
    override public void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        FindGrayscaleFeature();

        if (m_grayscaleFeature != null)
            m_grayscaleFeature.SetActive(false);

        if (m_loseScreen != null)
            m_loseScreen.SetActive(false);

        m_permButtonsVisible.OnValueChanged += OnPermanentButtonsVisibilityChanged;
        PermButtonsActivate(m_permButtonsVisible.Value);

        if (!IsServer)
            return;

        CoopRunTracker.Instance.CheckSceneStarted(SceneManager.GetActiveScene().name);

        NetworkManager.OnClientConnectedCallback += SpawnPlayer;
        NetworkManager.SceneManager.OnLoadEventCompleted += HandleSceneLoadCompleted;

        if (m_endGoal1 != null)
            m_endGoal1.OnGoalStateChanged += CheckWinCondition;

        if (m_endGoal2 != null)
            m_endGoal2.OnGoalStateChanged += CheckWinCondition;

    }

    private void AntiSoftlockProtocolV1()
    {
        if (!IsServer || potentialSoftlock)
            return;

        if (HasFallenOff != null && HasFallenOff.HasFallen)
        {
            potentialSoftlock = true;

            m_permButtonsVisible.Value = potentialSoftlock;

            PermButtonsActivate(m_permButtonsVisible.Value);
        }
    }

    private void OnPermanentButtonsVisibilityChanged(bool oldValue, bool newValue)
    {
        PermButtonsActivate(newValue);
    }

    private void PermButtonsActivate(bool visible)
    { 
        if(!visible)
            return;

        if (m_permButtons == null || m_permButtonSpawnPoints == null)
        {
            Debug.LogError(
                "Permanent buttons or permanent-button spawn points are not assigned.");
            return;
        }

        if (m_permButtons.Length != m_permButtonSpawnPoints.Length)
        {
            Debug.LogWarning(
                $"Permanent button count ({m_permButtons.Length}) does not match " +
                $"spawn-point count ({m_permButtonSpawnPoints.Length}). " +
                "Only matching entries will be positioned.");
        }

        int buttonCount = Mathf.Min(
            m_permButtons.Length,
            m_permButtonSpawnPoints.Length);

        for (int i = 0; i < buttonCount; i++)
        {
            GameObject button = m_permButtons[i];
            Transform spawnPoint = m_permButtonSpawnPoints[i];

            if (button == null || spawnPoint == null)
                continue;

            button.transform.SetPositionAndRotation(
                spawnPoint.position,
                spawnPoint.rotation);
        }

    }

    private void CheckWinCondition()
    {
        if (!IsServer || m_winTriggered)
            return;

        if (m_endGoal1 == null || m_endGoal2 == null)
        {
            Debug.LogError("End goal references are missing.");
            return;
        }

        if (!m_endGoal1.IsGoalReached && !m_endGoal2.IsGoalReached)
            return;

        string currentSceneName =
        SceneManager.GetActiveScene().name;

        CoopRunTracker.Instance.CheckForFinalLevelCompletion(
            currentSceneName);

        m_winTriggered = true;

        int nextSceneBuildIndex =
            SceneManager.GetActiveScene().buildIndex + 1;

        if (nextSceneBuildIndex >= SceneManager.sceneCountInBuildSettings)
        {
            Debug.Log("The third level has been completed.");
            return;
        }

        string nextScenePath =
            SceneUtility.GetScenePathByBuildIndex(nextSceneBuildIndex);

        string nextSceneName =
            Path.GetFileNameWithoutExtension(nextScenePath);

        NetworkManager.SceneManager.LoadScene(
            nextSceneName,
            LoadSceneMode.Single);

    } 
    private void CheckAlive()
    {
        if (!IsServer || m_loseTriggered || NetworkManager.ConnectedClientsList.Count < 2)
            return;

        foreach (ulong clientId in NetworkManager.ConnectedClientsIds)
        {
            if (!m_deadPlayers.Contains(clientId))
                return;
        }

        m_loseTriggered = true;
        BeginLoseSequenceClientRpc();
        StartCoroutine(RestartLevelAfterDelay());
    }


    public void RegisterPlayerDeath(ulong clientId)
    {
        if (!IsServer)
            return;

        if (!m_deadPlayers.Add(clientId))
            return;

        CoopRunTracker.Instance.RegisterPlayerDeath(clientId);

        // The first player death reveals both permanent buttons.
        m_permButtonsVisible.Value = true;
    }

    public static bool IsDeadWeight(PlayerRunStats player, PlayerRunStats otherPlayer)
    {
        return player.Deaths > otherPlayer.Deaths;
    }

    [Rpc(SendTo.Everyone)]
    private void BeginLoseSequenceClientRpc()
    {
        NetworkObject localPlayer =
            NetworkManager.Singleton.LocalClient.PlayerObject;

        if (localPlayer != null && m_overviewCameraPoint != null)
        {
            CameraFollow cameraFollow =
                localPlayer.GetComponent<CameraFollow>();

            if (cameraFollow != null)
            {
                cameraFollow.SwitchToOverviewCamera(
                    m_overviewCameraPoint
                );
            }
        }

        if (m_grayscaleFeature != null)
            m_grayscaleFeature.SetActive(true);

        if (m_loseScreen != null)
            m_loseScreen.SetActive(true);
    }

    private IEnumerator RestartLevelAfterDelay()
    {
        yield return new WaitForSeconds(m_restartDelay);

        CoopRunTracker.Instance.RegisterRestart();

        if (m_twoPlayerWallTrigger != null)
        {
            m_twoPlayerWallTrigger.DespawnWallServer();
        }

        NetworkManager.SceneManager.LoadScene(
            SceneManager.GetActiveScene().name,
            LoadSceneMode.Single);
    }

    private void Update()
    {
        AntiSoftlockProtocolV1();
        CheckAlive();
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
        m_permButtonsVisible.OnValueChanged -= OnPermanentButtonsVisibilityChanged;

        if (IsServer)
        {
            NetworkManager.OnClientConnectedCallback -= SpawnPlayer; 
            NetworkManager.SceneManager.OnLoadEventCompleted -= HandleSceneLoadCompleted;

            if (m_endGoal1 != null)
                m_endGoal1.OnGoalStateChanged -= CheckWinCondition;

            if (m_endGoal2 != null)
                m_endGoal2.OnGoalStateChanged -= CheckWinCondition;

        }

        base.OnNetworkDespawn();
    }

    private void SpawnPlayer(ulong clientID)
    {
        if (!NetworkManager.ConnectedClients.TryGetValue(
            clientID,
            out NetworkClient client))
        {
            Debug.LogWarning($"Client {clientID} disconnected before spawning.");
            return;
        }

        if (client.PlayerObject != null)
            return;

        if (m_playerPrefab == null)
        {
            Debug.LogError("Player prefab is not assigned.");
            return;
        }

        NetworkObject playerObject = Instantiate(m_playerPrefab).GetComponent<NetworkObject>();

        if (playerObject == null)
        {
            Debug.LogError("Player prefab does not contain a NetworkObject.");
            return;
        }

        playerObject.SpawnAsPlayerObject(clientID, true);
        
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
