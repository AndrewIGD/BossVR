using UnityEngine;
using DG.Tweening;

public class Cage : Damageable
{
    private VRLocomotion _bossLocomotion;
    private bool _isBroken = false;

    private void Start()
    {
        _bossLocomotion = FindObjectOfType<VRLocomotion>();
        
        // Ensure it's disabled if the cage starts active
        if (_bossLocomotion != null)
        {
            _bossLocomotion.enabled = false;
        }
    }

    private void OnEnable()
    {
        if (_bossLocomotion != null)
        {
            _bossLocomotion.enabled = false;
        }
    }

    private void OnDisable()
    {
        // Safety fallback: if the cage is destroyed or disabled manually, free the boss
        if (_bossLocomotion != null && !_isBroken)
        {
            _bossLocomotion.enabled = true;
        }
    }

    public override void TakeDamage(float damage, Collider attackerCollider = null, AbstractPlayer sourcePlayer = null)
    {
        if (_isBroken) return;
        base.TakeDamage(damage, attackerCollider, sourcePlayer);
    }

    protected override void Die()
    {
        if (_isBroken) return;
        _isBroken = true;

        if (_bossLocomotion != null)
        {
            _bossLocomotion.enabled = true;
        }

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
        }

        transform.DOMoveY(transform.position.y + 200f, 5f).OnComplete(() =>
        {
            if (rb != null)
            {
                Destroy(rb);
            }
            gameObject.SetActive(false);
        });
        
        if (Collider != null)
        {
            Collider.enabled = false;
        }
    }
}
