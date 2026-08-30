using UnityEngine;
using System.Collections.Generic;

public class Sword : MonoBehaviour
{
    private float _damage;
    private Team _team;
    
    private HashSet<Damageable> _damagedEntities = new HashSet<Damageable>();
    private Collider _collider;
    private Damageable _ownerDamageable;
    private AbstractPlayer _ownerPlayer;

    public Team Team => _team;

    private void Awake()
    {
        _collider = GetComponent<Collider>();
    }

    private void Start()
    {
        _ownerDamageable = GetComponentInParent<Damageable>();
        if (_ownerDamageable != null)
        {
            _team = _ownerDamageable.Team;
        }

        _ownerPlayer = GetComponentInParent<AbstractPlayer>();
        if (_ownerPlayer != null)
        {
            _damage = _ownerPlayer.Damage;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        Damageable damageable = other.GetComponent<Damageable>();
        if (damageable != null && damageable.Team != _team && !_damagedEntities.Contains(damageable))
        {
            Collider attackerCollider = _ownerDamageable != null ? _ownerDamageable.Collider : _collider;
            damageable.TakeDamage(_damage, attackerCollider, _ownerPlayer);
            _damagedEntities.Add(damageable);
        }
    }

    private void OnDisable()
    {
        ClearHitList();
    }

    public void ClearHitList()
    {
        _damagedEntities.Clear();
        if (_collider != null && _collider.enabled)
        {
            _collider.enabled = false;
            _collider.enabled = true;
        }
    }
}
