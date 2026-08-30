using System.Collections.Generic;
using UnityEngine;

public struct PlayerScoreData
{
    public Team Team;
    public float Score;
}

[CreateAssetMenu(fileName = "WinManager", menuName = "BossVR/WinManager")]
public class WinManager : ScriptableObject
{
    private static WinManager _instance;
    public static WinManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = Resources.Load<WinManager>("WinManager");
            }
            return _instance;
        }
    }

    public Team WinningTeam;
    
    // We can't easily serialize dictionaries in Unity Inspector by default, but we don't need to see it in Inspector for logic
    public Dictionary<string, PlayerScoreData> PlayerScores = new Dictionary<string, PlayerScoreData>();

    public void ResetManager()
    {
        WinningTeam = Team.Boss; // Default to Boss winning
        PlayerScores.Clear();
    }

    public void AddScore(string playerName, float amount, Team team)
    {
        if (string.IsNullOrEmpty(playerName)) return;
        
        if (!PlayerScores.ContainsKey(playerName))
        {
            PlayerScores[playerName] = new PlayerScoreData { Team = team, Score = 0f };
        }
        
        var data = PlayerScores[playerName];
        data.Score += amount;
        PlayerScores[playerName] = data;
    }
}
