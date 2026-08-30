using UnityEngine;

public class ShieldedDamageable : Damageable
{
    [SerializeField] private GameObject _shieldHitEffectPrefab;
    [SerializeField] private AudioClip _shieldSfx;
    private Shield _activeShield;

    public bool HasActiveShield => _activeShield != null && _activeShield.isActiveAndEnabled;

    public void SetShield(Shield shield)
    {
        _activeShield = shield;
    }

    public void TriggerBlockEffect(Vector3 attackerPosition)
    {
        if (_shieldSfx != null)
        {
            AudioSource.PlayClipAtPoint(_shieldSfx, Vector3.zero);
        }

        if (_shieldHitEffectPrefab != null && _activeShield != null)
        {
            Vector3 spawnPos = _activeShield.transform.position;
            Quaternion spawnRot = Quaternion.identity;
            
            Collider shieldCol = _activeShield.GetComponent<Collider>();
            if (shieldCol != null)
            {
                spawnPos = shieldCol.ClosestPoint(attackerPosition);
            }
            
            Vector3 diff = attackerPosition - _activeShield.transform.position;
            if (diff != Vector3.zero)
            {
                spawnRot = Quaternion.LookRotation(diff);
            }

            GameObject vfx = Instantiate(_shieldHitEffectPrefab, spawnPos, spawnRot);
            Destroy(vfx, 3f);
        }
    }

    public override void TakeDamage(float damage, Collider attackerCollider = null, AbstractPlayer sourcePlayer = null)
    {
        if (_activeShield != null && _activeShield.isActiveAndEnabled && attackerCollider != null)
        {
            if (_activeShield.IsBlocking(attackerCollider, Collider))
            {
                TriggerBlockEffect(attackerCollider.transform.position);
                return; // Damage negated
            }
        }

        base.TakeDamage(damage, attackerCollider, sourcePlayer);
    }
}
