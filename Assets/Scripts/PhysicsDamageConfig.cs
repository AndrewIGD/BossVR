using UnityEngine;

[CreateAssetMenu(fileName = "PhysicsDamageConfig", menuName = "Configs/PhysicsDamageConfig")]
public class PhysicsDamageConfig : ScriptableObject
{
    public float BonkDamageMultiplier = 15f;
    public float BonkVelocityThreshold = 3f;
    
    public float BounceDamageMultiplier = 10f;
    public float BounceThrowableThreshold = 10f;
}
