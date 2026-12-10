using System;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using Unity.Services.Leaderboards;
using Unity.Services.Leaderboards.Models;
using UnityEngine;

public class DisplayLeaderboard : MonoBehaviour
{
    [Header("Leaderboard IDs")]
    [SerializeField]
    private string timeLeaderboardId =
        "coop-completion-time";

    [SerializeField]
    private string restartLeaderboardId =
        "coop-restarts";

    [Header("UI Text Fields")]
    [SerializeField] private TMP_Text timeLeaderboardText;
    [SerializeField] private TMP_Text restartLeaderboardText;
    

    [SerializeField] private int numberOfEntries = 10;

    private async void Start()
    {
        await LoadLeaderboards();
    }

    public async void RefreshLeaderboards()
    {
        await LoadLeaderboards();
    }

    private async Task LoadLeaderboards()
    {
        

        try
        {
            var timeScores =
                await LeaderboardsService.Instance.GetScoresAsync(
                    timeLeaderboardId,
                    new GetScoresOptions
                    {
                        Limit = numberOfEntries
                    });

            var restartScores =
                await LeaderboardsService.Instance.GetScoresAsync(
                    restartLeaderboardId,
                    new GetScoresOptions
                    {
                        Limit = numberOfEntries
                    });

            DisplayTimeScores(timeScores);
            DisplayRestartScores(restartScores);

            
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);

            
        }
    }

    private void DisplayTimeScores(
        LeaderboardScoresPage timeScores)
    {
        StringBuilder text = new StringBuilder();

        foreach (var entry in timeScores.Results)
        {
            int milliseconds = Convert.ToInt32(entry.Score);

            TimeSpan time =
                TimeSpan.FromMilliseconds(milliseconds);

            string formattedTime =
                $"{(int)time.TotalMinutes:00}:" +
                $"{time.Seconds:00}." +
                $"{time.Milliseconds:000}";

            string playerName = string.IsNullOrWhiteSpace(
                entry.PlayerName)
                ? "Unknown Player"
                : entry.PlayerName;

            text.AppendLine(
                $"{entry.Rank}. {playerName} - {formattedTime}");
        }

        timeLeaderboardText.text = text.ToString();
    }

    private void DisplayRestartScores(
        LeaderboardScoresPage restartScores)
    {
        StringBuilder text = new StringBuilder();

        foreach (var entry in restartScores.Results)
        {
            string playerName = string.IsNullOrWhiteSpace(
                entry.PlayerName)
                ? "Unknown Player"
                : entry.PlayerName;

            int restarts = Convert.ToInt32(entry.Score);

            text.AppendLine(
                $"{entry.Rank}. {playerName} - {restarts} restarts");
        }

        restartLeaderboardText.text = text.ToString();
    }
}
