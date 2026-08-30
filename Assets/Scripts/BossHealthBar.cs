using UnityEngine;

public class BossHealthBar : MonoBehaviour
{
    [SerializeField] private Damageable _bossDamageable;
    private Vector3 _initialScale;

    private void Start()
    {
        _initialScale = transform.localScale;
    }

    private void Update()
    {
        if (_bossDamageable != null)
        {
            Vector3 newScale = _initialScale;
            newScale.x = _initialScale.x * _bossDamageable.HealthPercent;
            transform.localScale = newScale;
        }
    }
}
