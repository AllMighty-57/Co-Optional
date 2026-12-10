using System;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Netcode;
using Unity.Services.Leaderboards;
using UnityEngine;

public struct PlayerRunStats : INetworkSerializable, System.IEquatable<PlayerRunStats>
{
    public ulong ClientId;
    public FixedString64Bytes PlayerName;
    public int Deaths;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref ClientId);
        serializer.SerializeValue(ref PlayerName);
        serializer.SerializeValue(ref Deaths);
    }

    public bool Equals(PlayerRunStats other)
    {
        return ClientId == other.ClientId;
    }
}

public class CoopRunTracker : MonoBehaviour
{
    public static CoopRunTracker Instance { get; private set; }
    public NetworkList<PlayerRunStats> PlayerStats { get; private set; }

    public NetworkVariable<int> FinalTimeMilliseconds =
        new NetworkVariable<int>();

    public NetworkVariable<int> TotalRestarts =
        new NetworkVariable<int>();

    [Header("Scene Names")]
    [SerializeField] private string firstLevelName = "GameScene1";
    [SerializeField] private string finalLevelName = "GameScene3";

    [Header("Leaderboard IDs")]
    [SerializeField]
    private string timeLeaderboardId =
        "coop-completion-time";

    [SerializeField]
    private string restartLeaderboardId =
        "coop-restarts";

    private double startTime;
    private int restartCount;
    private bool runStarted;
    private bool runCompleted;

    [Serializable]
    private class RunMetadata
    {
        public int completionTimeMilliseconds;
        public int restarts;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        PlayerStats = new NetworkList<PlayerRunStats>();
    }

    public void CheckSceneStarted(string sceneName)
    {
        if (sceneName != firstLevelName)
            return;

        BeginRun();
    }

    private void BeginRun()
    {
        if (runStarted)
            return;

        if (NetworkManager.Singleton == null ||
            !NetworkManager.Singleton.IsServer)
        {
            return;
        }

        startTime = NetworkManager.Singleton.ServerTime.Time;
        restartCount = 0;
        runStarted = true;
        runCompleted = false;

        Debug.Log("Leaderboard timer started.");
    }
    public void RegisterPlayer(ulong clientId, string playerName)
    {
        if (!NetworkManager.Singleton.IsServer)
            return;

        for (int i = 0; i < PlayerStats.Count; i++)
        {
            if (PlayerStats[i].ClientId != clientId)
                continue;

            PlayerRunStats updatedStats = PlayerStats[i];
            updatedStats.PlayerName = playerName;
            PlayerStats[i] = updatedStats;
            return;
        }

        PlayerStats.Add(new PlayerRunStats
        {
            ClientId = clientId,
            PlayerName = playerName,
            Deaths = 0
        });
    }

    public void RegisterPlayerDeath(ulong clientId)
    {
        if (!NetworkManager.Singleton.IsServer)
            return;

        for (int i = 0; i < PlayerStats.Count; i++)
        {
            if (PlayerStats[i].ClientId != clientId)
                continue;

            PlayerRunStats updatedStats = PlayerStats[i];
            updatedStats.Deaths++;
            PlayerStats[i] = updatedStats;
            return;
        }

        PlayerStats.Add(new PlayerRunStats
        {
            ClientId = clientId,
            PlayerName = $"Player {clientId + 1}",
            Deaths = 1
        });
    }

    public bool TryGetPlayerStats(ulong clientId, out PlayerRunStats stats)
    {
        for (int i = 0; i < PlayerStats.Count; i++)
        {
            if (PlayerStats[i].ClientId == clientId)
            {
                stats = PlayerStats[i];
                return true;
            }
        }

        stats = default;
        return false;
    }
    public void RegisterRestart()
    {
        if (!runStarted || runCompleted)
            return;

        if (NetworkManager.Singleton == null ||
            !NetworkManager.Singleton.IsServer)
        {
            return;
        }

        restartCount++;

        Debug.Log($"Game restart counted: {restartCount}");
    }

    public void CheckForFinalLevelCompletion(string sceneName)
    {
        if (sceneName != finalLevelName)
            return;

        CompleteRun();
    }

    private async void CompleteRun()
    {
        if (!runStarted || runCompleted)
            return;

        if (NetworkManager.Singleton == null ||
            !NetworkManager.Singleton.IsServer)
        {
            return;
        }

        runCompleted = true;

        double elapsedSeconds =
            NetworkManager.Singleton.ServerTime.Time - startTime;

        int elapsedMilliseconds =
            Mathf.RoundToInt((float)(elapsedSeconds * 1000.0));

        FinalTimeMilliseconds.Value = elapsedMilliseconds;
        TotalRestarts.Value = restartCount;

        await SubmitScores(elapsedMilliseconds, restartCount);
    }

    private async Task SubmitScores(
        int elapsedMilliseconds,
        int restarts)
    {
        try
        {
            RunMetadata metadata = new RunMetadata
            {
                completionTimeMilliseconds = elapsedMilliseconds,
                restarts = restarts
            };

            await LeaderboardsService.Instance.AddPlayerScoreAsync(
                timeLeaderboardId,
                elapsedMilliseconds,
                new AddPlayerScoreOptions
                {
                    Metadata = metadata
                });

            await LeaderboardsService.Instance.AddPlayerScoreAsync(
                restartLeaderboardId,
                restarts,
                new AddPlayerScoreOptions
                {
                    Metadata = metadata
                });

            Debug.Log(
                $"Leaderboard result submitted. " +
                $"Time: {elapsedMilliseconds} ms, " +
                $"Restarts: {restarts}");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
    }
}
