using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EndScreenResults : MonoBehaviour
{
    [SerializeField] private TMP_Text playerOneText;
    [SerializeField] private TMP_Text playerOneDeaths;

    [SerializeField] private TMP_Text playerTwoText;
    [SerializeField] private TMP_Text playerTwoDeaths;

    [SerializeField] private TMP_Text completionTimeText;
    [SerializeField] private TMP_Text restartCountText;

    [SerializeField] private TMP_Text deadWeightedPlayer;
    
    public GameObject statsScreen;
    public GameObject leaderboardScreen;
    public GameObject endScreen;

    private void Start()
    {
        DisplayResults();
    }

    private void DisplayResults()
    {
        CoopRunTracker tracker = CoopRunTracker.Instance;

        if (tracker == null)
        {
            Debug.LogError("CoopRunTracker was not found.");
            return;
        }

        TimeSpan completionTime = TimeSpan.FromMilliseconds(tracker.FinalTimeMilliseconds.Value);

        completionTimeText.text =
            $"Total Time: /n{(int)completionTime.TotalMinutes:00}:" +
            $"{completionTime.Seconds:00}." +
            $"{completionTime.Milliseconds:000}";

        restartCountText.text =
            $"Levels Restarted: {tracker.TotalRestarts.Value}";

        if (tracker.PlayerStats.Count < 2)
        {
            Debug.LogWarning("Two player statistics were not found.");
            return;
        }

        PlayerRunStats playerOne = tracker.PlayerStats[0];
        PlayerRunStats playerTwo = tracker.PlayerStats[1];

        playerOneText.text = $"{playerOne.PlayerName}"; 
        playerOneDeaths.text = $"Deaths: {playerOne.Deaths}"; 

        

        playerTwoText.text = $"{playerTwo.PlayerName}";
        playerTwoDeaths.text = $"Deaths: {playerTwo.Deaths}"; 

        if (playerOne.Deaths > playerTwo.Deaths)
        {
            deadWeightedPlayer.text = $"{playerOne.PlayerName}";
        }
        else if (playerTwo.Deaths > playerOne.Deaths)
        {
            deadWeightedPlayer.text = $"{playerTwo.PlayerName}";
        }
        
    } 
    public void ToEndscreen()
    {
        SetScreen(endScreen);
    } 
    public void ToLeaderboard()
    {
        SetScreen(leaderboardScreen);
    }

    void SetScreen(GameObject screen)
    {
        // disable all other screens
        statsScreen.SetActive(false);
        endScreen.SetActive(false);
        leaderboardScreen.SetActive(false);

        // activate the requested screen
        screen.SetActive(true);
    }
    public void QuitGame()
    {
        // Logs a message so you can verify it works in the Editor
        Debug.Log("Quitting game...");

        // Closes the built application
        Application.Quit();

        // Optional: Stops Play Mode if you are testing inside the Unity Editor
        #if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
        #endif
    }

}
