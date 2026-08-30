using UnityEngine;

public abstract class AbstractPlayer : MonoBehaviour, IPickupable
{
    [SerializeField] private float _spellCooldown;
    [SerializeField] private float _damage;
    [SerializeField] private float _movementSpeed = 5f;
    [SerializeField] private float _combatMovementSpeed = 2f;
    [SerializeField] private float _rotationSpeed = 720f;
    [SerializeField] private Animator _legsAnimator;
    [SerializeField] private Animator _bodyAnimator;
    [SerializeField] private AudioClip _attackSfx;

    public float Damage => _damage;
    public string PlayerName { get; set; }
    public float SpellCooldownProgress
    {
        get
        {
            if (_spellCooldown <= 0f) return 1f;
            float elapsed = Time.time - _lastSpellTime;
            return Mathf.Clamp01(elapsed / _spellCooldown);
        }
    }
    protected Animator BodyAnimator => _bodyAnimator;

    private AbstractController _controller;
    private bool _allowFollowup;
    private int _attackCombo = 0;
    protected float _lastSpellTime = -Mathf.Infinity;

    private bool _isLaunched;
    private bool _isPickedUp;
    private float _launchTime;
    private bool _hasBounced;
    private float _halfHeight;
    private Rigidbody _rb;
    private Vector3 _prevPos;
    private Vector3 _kinematicVelocity;
    private float _lastBonkTime;
    
    [SerializeField] private float _launchGravity = 30f;
    [SerializeField] private float _fallDamageMultiplier = 1f;
    [SerializeField] private PhysicsDamageConfig _physicsConfig;

    public void Launch(Vector3 velocity)
    {
        _isLaunched = true;
        _launchTime = Time.time;
        _hasBounced = false;
        
        if (_rb != null)
        {
            _rb.linearVelocity = velocity;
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
            _rb.useGravity = !state;
        }

        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.isTrigger = state;
        }
    }

    public Transform GetTransform()
    {
        return transform;
    }

    public virtual bool CanBePickedUpByBoss()
    {
        Damageable dmg = GetComponent<Damageable>();
        return dmg == null || dmg.Team != Team.Boss;
    }

    public Vector3 GetVelocity()
    {
        return _isPickedUp ? _kinematicVelocity : (_rb != null ? _rb.linearVelocity : Vector3.zero);
    }

    public void SetController(AbstractController controller)
    {
        _controller = controller;
        if (_controller is RemoteController rc)
        {
            rc.OnDisconnected += OnControllerDisconnected;
        }
    }

    private void OnControllerDisconnected()
    {
        Damageable dmg = GetComponent<Damageable>();
        if (dmg != null)
        {
            dmg.TakeDamage(99999f);
        }
    }

    protected virtual void OnDestroy()
    {
        if (_controller is RemoteController rc)
        {
            rc.OnDisconnected -= OnControllerDisconnected;
        }
        
        var damageable = GetComponent<Damageable>();
        if (damageable != null)
        {
            damageable.OnDie -= HandleDeath;
            damageable.OnTakeDamage -= HandleTakeDamage;
        }
    }

    protected virtual void Start()
    {
        _rb = GetComponent<Rigidbody>();
        
        var damageable = GetComponent<Damageable>();
        if (damageable != null)
        {
            damageable.OnDie += HandleDeath;
            damageable.OnTakeDamage += HandleTakeDamage;
        }

        if (_controller == null)
        {
            _controller = new DummyController();
        }

        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            _halfHeight = col.bounds.extents.y;
        }
        else
        {
            Renderer modelRenderer = GetComponentInChildren<Renderer>();
            if (modelRenderer != null)
            {
                _halfHeight = modelRenderer.bounds.size.y / 2f;
            }
        }
    }

    private void HandleDeath()
    {
        if (_controller is RemoteController remoteController)
        {
            remoteController.NotifyDeath();
        }
    }

    private void HandleTakeDamage()
    {
        if (_controller is RemoteController remoteController)
        {
            remoteController.NotifyTakeDamage();
        }
    }

    protected virtual void Update()
    {
        if (transform.position.y < -100f)
        {
            var dmg = GetComponent<Damageable>();
            if (dmg != null && dmg.HealthPercent > 0)
            {
                dmg.TakeDamage(99999f);
            }
        }

        if (_isPickedUp) return;

        if (_isLaunched)
        {
            if (_rb != null)
            {
                _rb.AddForce(Vector3.down * _launchGravity, ForceMode.Acceleration);
            }
        }
        else
        {
            Move(_controller.GetMovementInput());
        }

        if (_bodyAnimator != null && _bodyAnimator.GetCurrentAnimatorStateInfo(0).IsName("idle"))
        {
            _allowFollowup = false;
            _attackCombo = 0;
        }

        if (_controller.GetAttackInput())
        {
            Attack();
        }

        if (_controller.GetSpellInput())
        {
            CastSpell();
        }
    }

    public void PlayAttackSfx()
    {
        if (_attackSfx != null)
        {
            AudioSource.PlayClipAtPoint(_attackSfx, Vector3.zero);
        }
    }

    public virtual void Move(Vector2 joystick)
    {
        Vector3 moveDir = new Vector3(joystick.x, 0, joystick.y);
        
        if (Camera.main != null)
        {
            float camYaw = Camera.main.transform.eulerAngles.y;
            moveDir = Quaternion.Euler(0, camYaw, 0) * moveDir;
        }

        float currentSpeed = GetCurrentMovementSpeed();

        transform.position += moveDir * currentSpeed * Time.deltaTime;

        if (moveDir != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDir, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, _rotationSpeed * Time.deltaTime);
        }

        if (_legsAnimator != null)
        {
            if (joystick != Vector2.zero)
            {
                _legsAnimator.Play("run");
            }
            else
            {
                _legsAnimator.Play("idle");
            }
        }
    }

    protected virtual float GetCurrentMovementSpeed()
    {
        bool isIdle = _bodyAnimator == null || _bodyAnimator.GetCurrentAnimatorStateInfo(0).IsName("idle");
        return isIdle ? _movementSpeed : _combatMovementSpeed;
    }

    public void Attack()
    {
        if (_bodyAnimator == null) return;

        bool isIdle = _bodyAnimator.GetCurrentAnimatorStateInfo(0).IsName("idle");

        if (isIdle || _allowFollowup)
        {
            CancelFollowup();

            if (_attackCombo == 0)
            {
                _bodyAnimator.Play("attackInit");
                _attackCombo = 2;
            }
            else if (_attackCombo == 1)
            {
                _bodyAnimator.Play("attack1");
                _attackCombo = 2;
            }
            else if (_attackCombo == 2)
            {
                _bodyAnimator.Play("attack2");
                _attackCombo = 1;
            }

            PerformAttack();
        }
    }

    public void AllowFollowup()
    {
        _allowFollowup = true;
    }

    public void CancelFollowup()
    {
        _allowFollowup = false;
    }

    protected virtual void PerformAttack() { }

    public void CastSpell()
    {
        if (_bodyAnimator == null) return;

        bool isIdle = _bodyAnimator.GetCurrentAnimatorStateInfo(0).IsName("idle");

        if ((isIdle || _allowFollowup) && Time.time >= _lastSpellTime + _spellCooldown)
        {
            CancelFollowup();
            _lastSpellTime = Time.time;
            PerformSpell();
        }
    }

    protected abstract void PerformSpell();

    protected virtual void FixedUpdate()
    {
        if (_isPickedUp)
        {
            _kinematicVelocity = (transform.position - _prevPos) / Time.fixedDeltaTime;
            _prevPos = transform.position;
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
                
                Debug.Log("Bonking " + relativeVel.magnitude);
                
                if (relativeVel.magnitude > _physicsConfig.BonkVelocityThreshold)
                {
                    _lastBonkTime = Time.time;
                    float damage = _physicsConfig.BonkDamageMultiplier * relativeVel.magnitude;

                    Damageable otherDmg = other.GetComponentInParent<Damageable>();
                    if (otherDmg != null && otherDmg.Team != Team.Boss)
                    {
                        otherDmg.TakeDamage(damage, null, this);
                    }

                    Damageable myDmg = GetComponent<Damageable>();
                    if (myDmg != null)
                    {
                        myDmg.TakeDamage(damage, null, other.GetComponentInParent<AbstractPlayer>());
                    }

                    Throwable otherThrow = other.GetComponentInParent<Throwable>();
                    if (otherThrow != null) otherThrow.Shatter();
                }
            }
        }
    }

    protected virtual void OnCollisionEnter(Collision collision)
    {
        if (_isLaunched)
        {
            float impactMagnitude = collision.relativeVelocity.magnitude;

            if (_physicsConfig != null)
            {
                Damageable otherDmg = collision.collider.GetComponentInParent<Damageable>();
                if (otherDmg != null && otherDmg.Team != Team.Boss)
                {
                    otherDmg.TakeDamage(_physicsConfig.BounceDamageMultiplier * impactMagnitude, null, this);
                }

                if (impactMagnitude > _physicsConfig.BounceThrowableThreshold)
                {
                    Throwable otherThrow = collision.collider.GetComponentInParent<Throwable>();
                    if (otherThrow != null)
                    {
                        otherThrow.Shatter();
                    }
                }
            }

            if (collision.gameObject.CompareTag("Ground"))
            {
                if (_rb != null)
                {
                    _rb.angularVelocity = Vector3.zero;
                }
                Vector3 euler = transform.eulerAngles;
                transform.eulerAngles = new Vector3(0f, euler.y, 0f);

                Damageable myDmg = GetComponent<Damageable>();
                if (myDmg != null)
                {
                    myDmg.TakeDamage(_fallDamageMultiplier * impactMagnitude, null, null);
                }

                if (Time.time - _launchTime < 1f && !_hasBounced)
                {
                    _hasBounced = true;
                }
                else
                {
                    _isLaunched = false;
                    if (_rb != null)
                    {
                        _rb.linearVelocity = Vector3.zero;
                        _rb.angularVelocity = Vector3.zero;
                    }
                    
                    if (collision.contactCount > 0)
                    {
                        float floorY = collision.GetContact(0).point.y;
                        transform.position = new Vector3(transform.position.x, floorY + _halfHeight, transform.position.z);
                    }
                }
            }
        }
    }
}
