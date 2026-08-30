using System;
using UnityEngine;

public class Damageable : MonoBehaviour
{
    [SerializeField] private float _maxHealth;
    [SerializeField] private Team _team;
    [SerializeField] private float _health;
    [SerializeField] private GameObject _damageEffectPrefab;
    [SerializeField] private AudioClip _takeDamageSfx;

    public event Action OnDie;
    public event Action OnTakeDamage;

    public Team Team
    {
        get => _team;
        set => _team = value;
    }
    public Collider Collider { get; private set; }
    public float HealthPercent => _maxHealth > 0 ? Mathf.Clamp01(_health / _maxHealth) : 0f;

    private void Awake()
    {
        _health = _maxHealth;
        Collider = GetComponent<Collider>();
    }

    public virtual void TakeDamage(float damage, Collider attackerCollider = null, AbstractPlayer sourcePlayer = null)
    {
        if (damage > 0)
        {
            if (_takeDamageSfx != null)
            {
                AudioSource.PlayClipAtPoint(_takeDamageSfx, Vector3.zero);
            }
            
            _health -= damage;
            OnTakeDamage?.Invoke();
            Debug.Log("Taking damage " + damage);
        }

        if (_damageEffectPrefab != null)
        {
            Vector3 spawnPos = transform.position;
            Quaternion spawnRot = Quaternion.identity;

            if (attackerCollider != null && Collider != null)
            {
                Collider[] colliders = GetComponentsInChildren<Collider>();
                if (colliders.Length > 1)
                {
                    float minDist = float.MaxValue;
                    foreach (var col in colliders)
                    {
                        Vector3 point = col.ClosestPoint(attackerCollider.transform.position);
                        float dist = Vector3.Distance(point, attackerCollider.transform.position);
                        if (dist < minDist)
                        {
                            minDist = dist;
                            spawnPos = point;
                        }
                    }
                }
                else
                {
                    spawnPos = Collider.ClosestPoint(attackerCollider.transform.position);
                }

                Vector3 diff = attackerCollider.transform.position - transform.position;
                if (diff != Vector3.zero)
                {
                    spawnRot = Quaternion.LookRotation(diff);
                }
            }

            GameObject vfx = Instantiate(_damageEffectPrefab, spawnPos, spawnRot);
            Destroy(vfx, 3f);
        }

        if (sourcePlayer != null && WinManager.Instance != null)
        {
            var sourceDmg = sourcePlayer.GetComponent<Damageable>();
            if (sourceDmg != null && sourceDmg.Team != this.Team)
            {
                WinManager.Instance.AddScore(sourcePlayer.PlayerName, damage, sourceDmg.Team);
            }
        }

        if (_health <= 0)
        {
            Die();
        }
    }

    public void Heal(float amount, AbstractPlayer sourcePlayer = null)
    {
        _health = Mathf.Min(_health + amount, _maxHealth);

        if (sourcePlayer != null && sourcePlayer.gameObject != this.gameObject && WinManager.Instance != null)
        {
            var sourceDmg = sourcePlayer.GetComponent<Damageable>();
            if (sourceDmg != null)
            {
                WinManager.Instance.AddScore(sourcePlayer.PlayerName, amount * 0.25f, sourceDmg.Team);
            }
        }
    }

    protected virtual void Die()
    {
        OnDie?.Invoke();
        gameObject.SetActive(false);
    }
}
