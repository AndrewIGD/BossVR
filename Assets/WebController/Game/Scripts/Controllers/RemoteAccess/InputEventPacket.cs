using System;

[Serializable]
public class BasePacket
{
    public string type;
}

[Serializable]
public class InputEventPacket : BasePacket
{
    public float x;
    public float y;
}

[Serializable]
public class PickPlayerRequestPacket : BasePacket
{
    public string name;
    public string characterClass; // "knight", "archer", "healer"
}

[Serializable]
public class PlayerPickedEventPacket : BasePacket
{
    public string name;
}

[Serializable]
public class CooldownPacket : BasePacket
{
    public float duration;
}

[Serializable]
public class UpdateStatsPacket : BasePacket
{
    public int health;
    public int maxHealth;
}

[Serializable]
public class BattleStatePacket : BasePacket
{
}
