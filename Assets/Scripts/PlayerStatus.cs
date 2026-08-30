using DG.Tweening;
using TMPro;
using UnityEngine;

public class PlayerStatus : MonoBehaviour
{
    [SerializeField] private RectTransform _healthFill;
    [SerializeField] private RectTransform _cooldownFill;
    [SerializeField] private TextMeshProUGUI _nameText;

    private AbstractPlayer _player;
    private Damageable _damageable;
    private Camera _mainCamera;
    
    private Vector3 _initialScale;
    [SerializeField] private float _initialDistance = 10f;
    
    private float _lastHealthPercent = 1f;
    private float _displayedHealth = 1f;
    private Vector3 _punchOffset = Vector3.zero;

    void Start()
    {
        _player = GetComponentInParent<AbstractPlayer>();
        _damageable = GetComponentInParent<Damageable>();
        _mainCamera = Camera.main;

        if (_player != null && _nameText != null)
        {
            _nameText.text = _player.PlayerName;
            
            if (_damageable != null)
            {
                if (_damageable.Team == Team.Red)
                {
                    _nameText.color = Color.red;
                }
                else if (_damageable.Team == Team.Blue)
                {
                    _nameText.color = Color.blue;
                }
            }
        }

        _initialScale = transform.localScale;
        
        if (_damageable != null)
        {
            _lastHealthPercent = _damageable.HealthPercent;
            _displayedHealth = _lastHealthPercent;
        }
    }

    void Update()
    {
        if (_healthFill != null && _damageable != null)
        {
            float targetHealth = _damageable.HealthPercent;
            
            if (targetHealth < _lastHealthPercent)
            {
                DOTween.Kill(this); // Stop previous punch
                _punchOffset = Vector3.zero;
                DOTween.Punch(() => _punchOffset, x => _punchOffset = x, _initialScale * 0.2f, 0.3f, 10, 1f).SetTarget(this);
            }
            
            _lastHealthPercent = targetHealth;
            _displayedHealth = Mathf.Lerp(_displayedHealth, targetHealth, Time.deltaTime * 10f);

            Vector3 scale = _healthFill.localScale;
            scale.x = _displayedHealth;
            _healthFill.localScale = scale;
        }

        if (_cooldownFill != null && _player != null)
        {
            Vector3 scale = _cooldownFill.localScale;
            scale.x = _player.SpellCooldownProgress;
            _cooldownFill.localScale = scale;
        }

        if (_mainCamera != null)
        {
            transform.LookAt(transform.position + _mainCamera.transform.rotation * Vector3.forward, _mainCamera.transform.rotation * Vector3.up);

            float currentDistance = Vector3.Distance(transform.position, _mainCamera.transform.position);
            transform.localScale = _initialScale * (currentDistance / _initialDistance) + _punchOffset;
        }
    }
}
