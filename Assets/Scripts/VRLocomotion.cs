using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class VRLocomotion : MonoBehaviour
{
    private enum HandState { Idle, Grabbing, Fisting, Pickup }

    [SerializeField] private Rigidbody _rb;
    [SerializeField] private Transform _xrOrigin;
    [SerializeField] private Transform _headset;
    [SerializeField] private Transform _leftHand;
    [SerializeField] private Transform _rightHand;
    [SerializeField] private InputActionProperty _leftGrip;
    [SerializeField] private InputActionProperty _rightGrip;
    [SerializeField] private InputActionProperty _rightJoystick;
    [SerializeField] private float _joystickSpeed = 5f;
    [SerializeField] private float _maxGrabDistance = 100f;
    [SerializeField] private LayerMask _groundLayer;
    [SerializeField] private float _locomotionMultiplier = 1f;
    [SerializeField] private float _extraGravity = 150f;
    [SerializeField] private float _springStrength = 150f;
    
    [Header("Fisting")]
    [SerializeField] private float _fistRadius = 2.0f;
    [SerializeField] private float _fistBaseDamage = 10f;
    [SerializeField] private float _fistLaunchMultiplier = 1f;
    [SerializeField] private LayerMask _fistLayerMask = ~0;
    [SerializeField] private float _fistVelocityThreshold = 1f;

    [Header("Pickup")]
    [SerializeField] private Vector3 _pickupBoxExtents = new Vector3(2f, 2f, 2f);
    [SerializeField] private float _pickupBoxLength = 5f;
    [SerializeField] private LayerMask _pickupLayerMask = ~0;

    [Header("Smash Attack")]
    [SerializeField] private float _smashVelocityThreshold = 15f;
    [SerializeField] private float _smashRadiusMultiplier = 0.5f;
    [SerializeField] private float _smashDamageMultiplier = 2f;
    [SerializeField] private float _smashLaunchMultiplier = 1f;

    [Header("Double Fist Smash")]
    [SerializeField] private float _fistSmashVelocityThreshold = 10f;
    [SerializeField] private float _fistSmashRadiusMultiplier = 0.5f;
    [SerializeField] private float _fistSmashDamageMultiplier = 2f;
    [SerializeField] private float _fistSmashLaunchMultiplier = 1f;
    [SerializeField] private float _fistSmashTriggerRadius = 1f;
    [SerializeField] private GameObject _bossSmashEffectPrefab;
    [SerializeField] private AudioClip _smashSfx;

    private IPickupable _leftPickedPlayer;
    private IPickupable _rightPickedPlayer;

    private System.Collections.Generic.HashSet<Damageable> _leftHitPlayers = new System.Collections.Generic.HashSet<Damageable>();
    private System.Collections.Generic.HashSet<Damageable> _rightHitPlayers = new System.Collections.Generic.HashSet<Damageable>();

    private HandState _leftState = HandState.Idle;
    private HandState _rightState = HandState.Idle;
    
    private HandState _prevLeftState = HandState.Idle;
    private HandState _prevRightState = HandState.Idle;

    private bool _wasLeftGripPressed;
    private bool _wasRightGripPressed;

    private bool _leftCanPickup;
    private bool _rightCanPickup;

    private Vector3 _prevLeftLocalPos;
    private Vector3 _prevRightLocalPos;

    private Vector3[] _leftVelocityBuffer = new Vector3[5];
    private int _leftBufferIndex = 0;
    private int _leftFramesTracked = 0;

    private Vector3[] _rightVelocityBuffer = new Vector3[5];
    private int _rightBufferIndex = 0;
    private int _rightFramesTracked = 0;

    private int _leftFistGroundHitFrame = -999;
    private int _rightFistGroundHitFrame = -999;
    private int _lastFistSmashFrame = -999;

    private CapsuleCollider _capsule;
    private Vector3 _prevVelocity;

    private void Start()
    {
        // Force pixel light count high in case the VR SDK auto-downgrades the quality tier
        QualitySettings.pixelLightCount = Mathf.Max(QualitySettings.pixelLightCount, 32);

        if (_rb == null) _rb = GetComponent<Rigidbody>();
        _rb.freezeRotation = true;
        
        _capsule = GetComponent<CapsuleCollider>();

        if (_leftHand != null) _prevLeftLocalPos = _leftHand.localPosition;
        if (_rightHand != null) _prevRightLocalPos = _rightHand.localPosition;

        if (_xrOrigin != null && PlayerPrefs.HasKey("CalibrationOffsetY"))
        {
            float savedY = PlayerPrefs.GetFloat("CalibrationOffsetY");
            _xrOrigin.localPosition = new Vector3(_xrOrigin.localPosition.x, savedY, _xrOrigin.localPosition.z);
        }
    }

    private void FixedUpdate()
    {
        if (_capsule != null && _headset != null)
        {
            Vector3 center = _capsule.center;
            center.x = _headset.localPosition.x;
            center.z = _headset.localPosition.z;
            _capsule.center = center;
        }

        bool leftGripPressed = _leftGrip.action != null && _leftGrip.action.ReadValue<float>() > 0.5f;
        bool rightGripPressed = _rightGrip.action != null && _rightGrip.action.ReadValue<float>() > 0.5f;

        Vector3 currentLeftLocalPos = _leftHand != null ? _leftHand.localPosition : Vector3.zero;
        Vector3 currentRightLocalPos = _rightHand != null ? _rightHand.localPosition : Vector3.zero;

        Vector3 leftHandWorldVel = CalculateHandVelocity(_leftHand, currentLeftLocalPos, _prevLeftLocalPos, _leftVelocityBuffer, ref _leftBufferIndex, ref _leftFramesTracked);
        Vector3 rightHandWorldVel = CalculateHandVelocity(_rightHand, currentRightLocalPos, _prevRightLocalPos, _rightVelocityBuffer, ref _rightBufferIndex, ref _rightFramesTracked);

        UpdateHandState(leftGripPressed, ref _wasLeftGripPressed, ref _leftState, _leftHand, UnityEngine.XR.XRNode.LeftHand, ref _leftPickedPlayer, ref _leftCanPickup);
        UpdateHandState(rightGripPressed, ref _wasRightGripPressed, ref _rightState, _rightHand, UnityEngine.XR.XRNode.RightHand, ref _rightPickedPlayer, ref _rightCanPickup);

        Vector3 avgLeftVel = GetAverageVelocity(_leftVelocityBuffer, _leftFramesTracked);
        Vector3 avgRightVel = GetAverageVelocity(_rightVelocityBuffer, _rightFramesTracked);

        if (avgLeftVel.magnitude < _fistVelocityThreshold) _leftHitPlayers.Clear();
        if (avgRightVel.magnitude < _fistVelocityThreshold) _rightHitPlayers.Clear();

        Vector3 totalLocomotionVelocity = Vector3.zero;
        int grabbingHands = 0;

        // Process Hand Actions
        if (_leftState == HandState.Grabbing)
            UpdateGrabMotion(leftHandWorldVel, ref totalLocomotionVelocity, ref grabbingHands);
        else if (_leftState == HandState.Fisting)
            UpdatePunchMotion(_leftHand, UnityEngine.XR.XRNode.LeftHand, avgLeftVel + _rb.linearVelocity, ref _leftState, _leftHitPlayers);
        else if (_leftState == HandState.Pickup && _leftPickedPlayer != null)
        {
            _leftPickedPlayer.GetTransform().position = _leftHand.position;
            _leftPickedPlayer.GetTransform().rotation = _leftHand.rotation;
        }

        if (_rightState == HandState.Grabbing)
            UpdateGrabMotion(rightHandWorldVel, ref totalLocomotionVelocity, ref grabbingHands);
        else if (_rightState == HandState.Fisting)
        {
            UpdatePunchMotion(_rightHand, UnityEngine.XR.XRNode.RightHand, avgRightVel + _rb.linearVelocity, ref _rightState, _rightHitPlayers);
            if (Physics.CheckSphere(_rightHand.position, _fistSmashTriggerRadius, _groundLayer)) _rightFistGroundHitFrame = Time.frameCount;
        }
        else if (_rightState == HandState.Pickup && _rightPickedPlayer != null)
        {
            _rightPickedPlayer.GetTransform().position = _rightHand.position;
            _rightPickedPlayer.GetTransform().rotation = _rightHand.rotation;
        }

        if (_leftState == HandState.Fisting && Physics.CheckSphere(_leftHand.position, _fistSmashTriggerRadius, _groundLayer))
        {
            _leftFistGroundHitFrame = Time.frameCount;
        }

        if (Mathf.Abs(_leftFistGroundHitFrame - _rightFistGroundHitFrame) <= 5 && Time.frameCount - _lastFistSmashFrame > 30)
        {
            if (Time.frameCount - _leftFistGroundHitFrame <= 5 && Time.frameCount - _rightFistGroundHitFrame <= 5)
            {
                float totalVel = (avgLeftVel + _rb.linearVelocity).magnitude + (avgRightVel + _rb.linearVelocity).magnitude;
                if (totalVel > _fistSmashVelocityThreshold)
                {
                    _lastFistSmashFrame = Time.frameCount;
                    Vector3 center = (_leftHand.position + _rightHand.position) / 2f;
                    ExecuteSmash(center, totalVel, _fistSmashRadiusMultiplier, _fistSmashDamageMultiplier, _fistSmashLaunchMultiplier);
                }
            }
        }

        Fall(grabbingHands, totalLocomotionVelocity);
        
        // Joystick locomotion
        Vector2 joyInput = _rightJoystick.action != null ? _rightJoystick.action.ReadValue<Vector2>() : Vector2.zero;
        if (grabbingHands == 0 && joyInput.sqrMagnitude > 0.01f)
        {
            Vector3 forward = _headset.forward;
            Vector3 right = _headset.right;
            forward.y = 0;
            right.y = 0;
            forward.Normalize();
            right.Normalize();
            
            Vector3 targetVel = (forward * joyInput.y + right * joyInput.x) * _joystickSpeed;
            Vector3 currentXZ = new Vector3(_rb.linearVelocity.x, 0, _rb.linearVelocity.z);
            Vector3 newXZ = Vector3.MoveTowards(currentXZ, targetVel, _springStrength * Time.fixedDeltaTime);
            _rb.linearVelocity = new Vector3(newXZ.x, _rb.linearVelocity.y, newXZ.z);
        }

        OnGrabEnd(leftGripPressed, rightGripPressed, grabbingHands, avgLeftVel, avgRightVel);

        _prevLeftLocalPos = currentLeftLocalPos;
        _prevRightLocalPos = currentRightLocalPos;
        
        _prevLeftState = _leftState;
        _prevRightState = _rightState;

        _prevVelocity = _rb.linearVelocity;
    }

    private void UpdateHandState(bool isPressed, ref bool wasPressed, ref HandState state, Transform hand, UnityEngine.XR.XRNode node, ref IPickupable pickedPlayer, ref bool canPickup)
    {
        bool hitEnemy = false;
        IPickupable bestPickup = null;

        if (hand != null)
        {
            RaycastHit[] hits = Physics.BoxCastAll(hand.position, _pickupBoxExtents, hand.forward, hand.rotation, _pickupBoxLength, _pickupLayerMask);
            float closestDist = float.MaxValue;
            
            foreach (RaycastHit hit in hits)
            {
                IPickupable pickup = hit.collider.GetComponentInParent<IPickupable>();
                if (pickup != null && pickup.CanBePickedUpByBoss())
                {
                    Vector3 rayPoint = hand.position + hand.forward * Vector3.Dot(hit.collider.bounds.center - hand.position, hand.forward);
                    float dist = Vector3.Distance(rayPoint, hit.collider.bounds.center);
                    
                    if (dist < closestDist)
                    {
                        closestDist = dist;
                        bestPickup = pickup;
                    }
                }
            }
            hitEnemy = bestPickup != null;
        }

        if (!isPressed)
        {
            state = HandState.Idle;
            
            // Haptic feedback when hovering over a pickupable target
            if (hitEnemy && !canPickup)
            {
                SendHaptic(node, 0.3f, 0.1f); // Light tick
            }
            canPickup = hitEnemy;
        }
        else if (isPressed && !wasPressed)
        {
            if (hitEnemy)
            {
                state = HandState.Pickup;
                pickedPlayer = bestPickup;
                pickedPlayer.SetPickedUp(true);
                SendHaptic(node, 0.9f, 0.2f); // Heavier pickup haptic
            }
            else if (hand != null && Physics.Raycast(hand.position, hand.forward, _maxGrabDistance, _groundLayer))
            {
                state = HandState.Grabbing;
                SendHaptic(node, 0.7f, 0.15f); // Standard grab haptic
            }
            else
            {
                state = HandState.Fisting;
            }
        }
        
        wasPressed = isPressed;
    }

    private void UpdateGrabMotion(Vector3 handWorldVel, ref Vector3 totalLocomotionVelocity, ref int grabbingHands)
    {
        totalLocomotionVelocity += -handWorldVel;
        grabbingHands++;
    }

    private void UpdatePunchMotion(Transform hand, UnityEngine.XR.XRNode node, Vector3 avgHandVel, ref HandState state, System.Collections.Generic.HashSet<Damageable> hitPlayers)
    {
        if (hand == null) return;

        Collider[] hits = Physics.OverlapSphere(hand.position, _fistRadius, _fistLayerMask);
        foreach (var hit in hits)
        {
            if (hit.transform.IsChildOf(this.transform)) continue;

            Damageable dmg = hit.GetComponentInParent<Damageable>();
            if (dmg != null && dmg.Team != Team.Boss && !hitPlayers.Contains(dmg))
            {
                bool isShielded = dmg is ShieldedDamageable sd && sd.HasActiveShield;

                float mag = avgHandVel.magnitude;
                if (mag > _fistVelocityThreshold)
                {
                    hitPlayers.Add(dmg);
                    
                    if (!isShielded)
                    {
                        dmg.TakeDamage(_fistBaseDamage * mag);
                    }
                    else
                    {
                        ((ShieldedDamageable)dmg).TriggerBlockEffect(hand.position);
                    }
                    
                    AbstractPlayer player = dmg.GetComponent<AbstractPlayer>();
                    if (player != null)
                    {
                        player.Launch(avgHandVel * _fistLaunchMultiplier);
                    }
                    
                    SendHaptic(node, 1.0f, 0.3f); // Stronger punch haptic
                }
            }
        }
    }

    private Vector3 CalculateHandVelocity(Transform hand, Vector3 currentLocalPos, Vector3 prevLocalPos, Vector3[] buffer, ref int bufferIndex, ref int framesTracked)
    {
        if (hand == null) return Vector3.zero;

        Vector3 localVel = (currentLocalPos - prevLocalPos) / Time.fixedDeltaTime;
        Vector3 worldVel = hand.parent != null ? hand.parent.TransformVector(localVel) : transform.TransformVector(localVel);
        
        buffer[bufferIndex] = worldVel;
        bufferIndex = (bufferIndex + 1) % buffer.Length;
        if (framesTracked < buffer.Length) framesTracked++;

        return worldVel;
    }

    private void SendHaptic(UnityEngine.XR.XRNode node, float amplitude = 0.7f, float duration = 0.15f)
    {
        UnityEngine.XR.InputDevice device = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(node);
        if (device.isValid)
        {
            device.SendHapticImpulse(0, amplitude, duration);
        }
    }

    private Vector3 GetAverageVelocity(Vector3[] buffer, int tracked)
    {
        Vector3 avg = Vector3.zero;
        int count = Mathf.Min(tracked, buffer.Length);
        if (count == 0) return avg;
        for (int i = 0; i < count; i++)
        {
            avg += buffer[i];
        }
        return avg / count;
    }

    private void Fall(int grabbingHands, Vector3 totalLocomotionVelocity)
    {
        if (grabbingHands > 0)
        {
            Vector3 targetVelocity = totalLocomotionVelocity * _locomotionMultiplier;
            _rb.linearVelocity = Vector3.MoveTowards(_rb.linearVelocity, targetVelocity, _springStrength * Time.fixedDeltaTime);
        }
        else
        {
            _rb.AddForce(Vector3.down * _extraGravity, ForceMode.Acceleration);
        }
    }

    private void OnGrabEnd(bool leftGripPressed, bool rightGripPressed, int grabbingHands, Vector3 avgLeftVel, Vector3 avgRightVel)
    {
        bool leftReleasedGrab = _prevLeftState == HandState.Grabbing && _leftState == HandState.Idle;
        bool rightReleasedGrab = _prevRightState == HandState.Grabbing && _rightState == HandState.Idle;

        if ((leftReleasedGrab || rightReleasedGrab) && grabbingHands == 0)
        {
            Vector3 throwVel = Vector3.zero;
            if (leftReleasedGrab) throwVel += -avgLeftVel;
            if (rightReleasedGrab) throwVel += -avgRightVel;
            
            throwVel *= _locomotionMultiplier;
            if (throwVel.y < 0) throwVel.y *= 0.5f;
            _rb.linearVelocity = throwVel;
        }

        if (_prevLeftState == HandState.Pickup && _leftState == HandState.Idle && _leftPickedPlayer != null)
        {
            _leftPickedPlayer.SetPickedUp(false);
            _leftPickedPlayer.Launch(avgLeftVel + _rb.linearVelocity);
            _leftPickedPlayer = null;
        }

        if (_prevRightState == HandState.Pickup && _rightState == HandState.Idle && _rightPickedPlayer != null)
        {
            _rightPickedPlayer.SetPickedUp(false);
            _rightPickedPlayer.Launch(avgRightVel + _rb.linearVelocity);
            _rightPickedPlayer = null;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Ground") || ((1 << collision.gameObject.layer) & _groundLayer) != 0)
        {
            if (_prevVelocity.y < 0 && Mathf.Abs(_prevVelocity.y) > _smashVelocityThreshold)
            {
                float impactSpeed = Mathf.Abs(_prevVelocity.y);
                Vector3 smashCenter = _capsule != null ? transform.TransformPoint(_capsule.center) : transform.position;
                ExecuteSmash(smashCenter, impactSpeed, _smashRadiusMultiplier, _smashDamageMultiplier, _smashLaunchMultiplier);
            }
        }
    }

    private void ExecuteSmash(Vector3 smashCenter, float impactSpeed, float radiusMult, float damageMult, float launchMult)
    {
        if (_smashSfx != null)
        {
            AudioSource.PlayClipAtPoint(_smashSfx, Vector3.zero);
        }

        if (_bossSmashEffectPrefab != null)
        {
            GameObject vfx = Instantiate(_bossSmashEffectPrefab, smashCenter, Quaternion.identity);
            Destroy(vfx, 3f);
        }

        float radius = impactSpeed * radiusMult;
        float maxDamage = impactSpeed * damageMult;
        float maxLaunchSpeed = impactSpeed * launchMult;

        Collider[] hits = Physics.OverlapSphere(smashCenter, radius);
        System.Collections.Generic.HashSet<Transform> hitTargets = new System.Collections.Generic.HashSet<Transform>();

        foreach (Collider hit in hits)
        {
            Damageable dmg = hit.GetComponentInParent<Damageable>();
            IPickupable pickup = hit.GetComponentInParent<IPickupable>();
            
            Transform targetTransform = dmg != null ? dmg.transform : (pickup != null ? pickup.GetTransform() : null);
            if (targetTransform == null || hitTargets.Contains(targetTransform)) continue;

            if (dmg == null || dmg.Team != Team.Boss)
            {
                bool isShielded = dmg is ShieldedDamageable sd && sd.HasActiveShield;

                hitTargets.Add(targetTransform);
                
                Vector3 diff = targetTransform.position - smashCenter;
                float dist = diff.magnitude;

                if (dist <= radius)
                {
                    float proximityRatio = 1f - (dist / radius);
                    
                    if (dmg != null)
                    {
                        if (!isShielded)
                        {
                            dmg.TakeDamage(maxDamage * proximityRatio);
                        }
                        else
                        {
                            ((ShieldedDamageable)dmg).TriggerBlockEffect(smashCenter);
                        }
                    }

                    if (pickup != null)
                    {
                        Vector3 horizDir = new Vector3(diff.x, 0, diff.z);
                        if (horizDir == Vector3.zero) horizDir = Vector3.forward;
                        else horizDir = horizDir.normalized;

                        Vector3 launchDir = horizDir * dist;
                        launchDir.y = radius - dist;
                        launchDir = launchDir.normalized;

                        pickup.Launch(launchDir * (maxLaunchSpeed * proximityRatio));
                    }
                }
            }
        }
    }
}
