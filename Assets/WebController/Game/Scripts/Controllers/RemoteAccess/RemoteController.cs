using System;
using UnityEngine;

public class RemoteController : AbstractController, IController
{
    public Vector2 Joystick { get; private set; }
    public Action<string> SendMessageToClient;
    public event Action OnDisconnected;

    private bool _inBattle = true;
    private bool _attackInput;
    private bool _spellInput;

    public RemoteController()
    {
    }

    public override Vector2 GetMovementInput()
    {
        return Joystick;
    }

    public override bool GetAttackInput()
    {
        return _attackInput;
    }

    public override bool GetSpellInput()
    {
        bool current = _spellInput;
        _spellInput = false;
        return current;
    }

    public void NotifyGameStarted()
    {
        var packet = new BattleStatePacket { type = "game_start" };
        SendMessageToClient?.Invoke(Newtonsoft.Json.JsonConvert.SerializeObject(packet));
    }
    
    public void NotifyCooldownStart(float durationSeconds)
    {
        var packet = new CooldownPacket { type = "cooldown_start", duration = durationSeconds };
        SendMessageToClient?.Invoke(Newtonsoft.Json.JsonConvert.SerializeObject(packet));
    }

    public void NotifyDeath()
    {
        var packet = new BasePacket { type = "player_dead" };
        SendMessageToClient?.Invoke(Newtonsoft.Json.JsonConvert.SerializeObject(packet));
    }

    public void NotifyTakeDamage()
    {
        var packet = new BasePacket { type = "take_damage" };
        SendMessageToClient?.Invoke(Newtonsoft.Json.JsonConvert.SerializeObject(packet));
    }

    public void UpdateStats(int health, int maxHealth)
    {
        var packet = new UpdateStatsPacket { type = "update_stats", health = health, maxHealth = maxHealth };
        SendMessageToClient?.Invoke(Newtonsoft.Json.JsonConvert.SerializeObject(packet));
    }

    public void SetJoystick(Vector2 value)
    {
        if (!_inBattle) return;
        Joystick = value;
    }

    public void HandlePacket(string message)
    {
        var basePacket = Newtonsoft.Json.JsonConvert.DeserializeObject<BasePacket>(message);
        if (basePacket != null)
        {
            if (basePacket.type == "joystick")
            {
                var inputPacket = Newtonsoft.Json.JsonConvert.DeserializeObject<InputEventPacket>(message);
                SetJoystick(new Vector2(inputPacket.x, inputPacket.y));
            }
            else if (basePacket.type == "attack_start")
            {
                _attackInput = true;
            }
            else if (basePacket.type == "attack_end")
            {
                _attackInput = false;
            }
            else if (basePacket.type == "spell")
            {
                _spellInput = true;
            }
            else if (basePacket.type == "ready")
            {
                // Ready packet could be handled here or by Server. 
                // We'll let server handle the initial connection.
            }
        }
    }

    public void NotifyDisconnected()
    {
        MainThreadDispatcher.Enqueue(() => {
            OnDisconnected?.Invoke();
        });
    }
}
