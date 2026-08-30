using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Throwable : MonoBehaviour, IPickupable
{
    [SerializeField] private float _baseDamage = 20f;
    [SerializeField] private float _destroyVelocityThreshold = 10f;
    [SerializeField] private float _launchGravity = 30f;
    [SerializeField] private PhysicsDamageConfig _physicsConfig;
    [SerializeField] private AudioClip _destroySfx;

    private Rigidbody _rb;
    private bool _isPickedUp;
    private bool _isLaunched;
    private Vector3 _prevPos;
    private Vector3 _kinematicVelocity;
    private float _lastBonkTime;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
    }

    private void Update()
    {
        if (_isLaunched && !_isPickedUp)
        {
            if (_rb != null)
            {
                _rb.AddForce(Vector3.down * _launchGravity, ForceMode.Acceleration);
            }
        }
    }

    private void FixedUpdate()
    {
        if (_isPickedUp)
        {
            _kinematicVelocity = (transform.position - _prevPos) / Time.fixedDeltaTime;
            _prevPos = transform.position;
        }
    }

    public void SetPickedUp(bool state)
    {
        _isPickedUp = state;
        _isLaunched = false;
        if (state) _prevPos = transform.position;

        if (_rb != null)
        {
            _rb.isKinematic = state;
        }

        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.isTrigger = state;
        }
    }

    public void Launch(Vector3 velocity)
    {
        _isLaunched = true;
        _isPickedUp = false;
        if (_rb != null)
        {
            _rb.linearVelocity = velocity;
        }
    }

    public Transform GetTransform()
    {
        return transform;
    }

    public bool CanBePickedUpByBoss()
    {
        return true;
    }

    public Vector3 GetVelocity()
    {
        return _isPickedUp ? _kinematicVelocity : (_rb != null ? _rb.linearVelocity : Vector3.zero);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (_isLaunched)
        {
            float impactMagnitude = collision.relativeVelocity.magnitude;
            
            if (impactMagnitude > _destroyVelocityThreshold)
            {
                Damageable dmg = collision.collider.GetComponentInParent<Damageable>();
                if (dmg != null && dmg.Team != Team.Boss)
                {
                    dmg.TakeDamage(_baseDamage * impactMagnitude);
                }
                
                Throwable otherThrow = collision.collider.GetComponentInParent<Throwable>();
                if (otherThrow != null)
                {
                    otherThrow.Shatter();
                }

                Shatter();
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_isPickedUp && _physicsConfig != null && Time.time - _lastBonkTime > 0.2f)
        {
            if (other.CompareTag("Ground") || other.CompareTag("Wall") || other.GetComponentInParent<AbstractPlayer>() != null || other.GetComponentInParent<Throwable>() != null)
            {
                IPickupable otherPickup = other.GetComponentInParent<IPickupable>();
                Rigidbody otherRb = other.attachedRigidbody;
                
                Vector3 otherVel = otherPickup != null ? otherPickup.GetVelocity() : (otherRb != null ? otherRb.linearVelocity : Vector3.zero);
                Vector3 relativeVel = _kinematicVelocity - otherVel;
                
                if (relativeVel.magnitude > _physicsConfig.BonkVelocityThreshold)
                {
                    _lastBonkTime = Time.time;
                    Damageable dmg = other.GetComponentInParent<Damageable>();
                    if (dmg != null && dmg.Team != Team.Boss)
                    {
                        dmg.TakeDamage(_physicsConfig.BonkDamageMultiplier * relativeVel.magnitude);
                    }
                    
                    Throwable otherThrow = other.GetComponentInParent<Throwable>();
                    if (otherThrow != null && otherThrow != this)
                    {
                        otherThrow.Shatter();
                    }
                }
            }
        }
    }

    public void Shatter()
    {
        if (_destroySfx != null)
        {
            AudioSource.PlayClipAtPoint(_destroySfx, Vector3.zero);
        }
        Destroy(gameObject);
    }
}
