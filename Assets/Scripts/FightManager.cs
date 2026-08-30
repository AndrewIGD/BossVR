using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public class FightManager : MonoBehaviour
{
    [SerializeField] private PlayerControllerManager _playerControllerManager;
    [SerializeField] private RemoteControllerServer _remoteControllerServer;
    [SerializeField] private List<Transform> _team1Spawns;
    [SerializeField] private List<Transform> _team2Spawns;
    
    private int _spawnedPlayers = 0;
    private Damageable[] _damageables;

    void Start()
    {
        if (WinManager.Instance != null)
        {
            WinManager.Instance.ResetManager();
        }
        SpawnPlayers();
        _damageables = FindObjectsOfType<Damageable>(true);
        
        FightCamera cam = FindObjectOfType<FightCamera>();
        if (cam != null)
        {
            cam.RefreshTargets();
        }
    }

    private void SpawnPlayers()
    {
        if (_playerControllerManager == null)
        {
            Debug.LogWarning("FightManager: PlayerControllerManager is not assigned.");
            return;
        }

        var pickedPlayers = _playerControllerManager.GetControllers().Where(c => c.IsPicked).ToList();
        
        // Shuffle the list to randomize player assignment order
        for (int i = 0; i < pickedPlayers.Count; i++)
        {
            var temp = pickedPlayers[i];
            int randomIndex = Random.Range(i, pickedPlayers.Count);
            pickedPlayers[i] = pickedPlayers[randomIndex];
            pickedPlayers[randomIndex] = temp;
        }
        
        int team1Index = 0;
        int team2Index = 0;
        int team1Count = 0;
        int team2Count = 0;

        foreach (var player in pickedPlayers)
        {
            GameObject prefab = _playerControllerManager.GetPrefab(player.Name);
            if (prefab != null)
            {
                bool isTeam1 = false;
                if (team1Count < team2Count) isTeam1 = true;
                else if (team2Count < team1Count) isTeam1 = false;
                else isTeam1 = Random.value > 0.5f;

                if (isTeam1) team1Count++;
                else team2Count++;

                Transform spawnPoint = null;

                if (isTeam1 && _team1Spawns != null && _team1Spawns.Count > 0)
                {
                    spawnPoint = _team1Spawns[team1Index % _team1Spawns.Count];
                    team1Index++;
                }
                else if (!isTeam1 && _team2Spawns != null && _team2Spawns.Count > 0)
                {
                    spawnPoint = _team2Spawns[team2Index % _team2Spawns.Count];
                    team2Index++;
                }
                else if (_team1Spawns != null && _team1Spawns.Count > 0)
                {
                    spawnPoint = _team1Spawns[team1Index % _team1Spawns.Count];
                    team1Index++;
                    isTeam1 = true;
                }
                else if (_team2Spawns != null && _team2Spawns.Count > 0)
                {
                    spawnPoint = _team2Spawns[team2Index % _team2Spawns.Count];
                    team2Index++;
                    isTeam1 = false;
                }

                Vector3 position = spawnPoint != null ? spawnPoint.position : Vector3.zero;
                Quaternion rotation = spawnPoint != null ? spawnPoint.rotation : Quaternion.identity;

                GameObject characterInstance = Instantiate(prefab, position, rotation);
                _spawnedPlayers++;

                AbstractPlayer abstractPlayer = characterInstance.GetComponent<AbstractPlayer>();
                if (abstractPlayer != null)
                {
                    abstractPlayer.PlayerName = player.PlayerName;
                    abstractPlayer.SetController(player.RemoteController);
                }

                Damageable damageable = characterInstance.GetComponentInChildren<Damageable>();
                if (damageable != null)
                {
                    damageable.Team = isTeam1 ? Team.Red : Team.Blue;
                }

                if (player.RemoteController != null)
                {
                    player.RemoteController.NotifyGameStarted();
                }
            }
        }
    }

    private void Update()
    {
        if (_spawnedPlayers == 0 || _damageables == null) return;

        bool bossAlive = false;
        bool redTeamAlive = false;
        bool blueTeamAlive = false;

        foreach (var d in _damageables)
        {
            if (d.gameObject.activeInHierarchy)
            {
                if (d.Team == Team.Boss) bossAlive = true;
                else if (d.Team == Team.Red) redTeamAlive = true;
                else if (d.Team == Team.Blue) blueTeamAlive = true;
            }
        }

        if (!bossAlive && (redTeamAlive ^ blueTeamAlive))
        {
            if (WinManager.Instance != null)
                WinManager.Instance.WinningTeam = redTeamAlive ? Team.Red : Team.Blue;
            
            BroadcastGameOver();
            SceneManager.LoadScene("Win");
        }
        else if (!redTeamAlive && !blueTeamAlive)
        {
            if (WinManager.Instance != null)
                WinManager.Instance.WinningTeam = Team.Boss;
            
            BroadcastGameOver();
            SceneManager.LoadScene("Win");
        }
    }

    private void BroadcastGameOver()
    {
        if (_remoteControllerServer != null && WinManager.Instance != null)
        {
            var dataList = new List<object>();
            foreach (var kvp in WinManager.Instance.PlayerScores)
            {
                dataList.Add(new {
                    name = kvp.Key,
                    team = kvp.Value.Team.ToString(),
                    score = Mathf.RoundToInt(kvp.Value.Score)
                });
            }

            var packet = new {
                type = "game_over",
                winningTeam = WinManager.Instance.WinningTeam.ToString(),
                scores = dataList
            };

            _remoteControllerServer.Broadcast(Newtonsoft.Json.JsonConvert.SerializeObject(packet));
        }
    }
}
