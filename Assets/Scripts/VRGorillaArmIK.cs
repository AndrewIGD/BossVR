using UnityEngine;

public class VRGorillaArmIK : MonoBehaviour
{
    [SerializeField] private Transform _shoulder;
    [SerializeField] private Transform _elbow;
    [SerializeField] private Transform _hand; // Optional, to calculate length
    [SerializeField] private Transform _target;
    [SerializeField] private Transform _poleTarget;
    
    [SerializeField] private float _upperArmLength = 0.5f;
    [SerializeField] private float _lowerArmLength = 0.5f;
    [SerializeField] private Vector3 _singularityFallbackDirection = Vector3.down;

    private float _smoothSpeed = 15f;
    private Vector3 _currentIKTargetPos;

    private void Start()
    {
        if (_target != null)
        {
            _currentIKTargetPos = _target.position;
        }

        // Try to auto-calculate lengths if we have the bones in a T-Pose
        if (_shoulder != null && _elbow != null)
        {
            _upperArmLength = Vector3.Distance(_shoulder.position, _elbow.position);
            
            if (_hand != null)
            {
                _lowerArmLength = Vector3.Distance(_elbow.position, _hand.position);
            }
        }
    }

    private void LateUpdate()
    {
        if (_shoulder == null || _elbow == null || _target == null) return;

        SolveIK();
    }

    private void SolveIK()
    {
        _currentIKTargetPos = Vector3.Lerp(_currentIKTargetPos, _target.position, Time.deltaTime * _smoothSpeed);
        Vector3 targetPos = _currentIKTargetPos;
        Vector3 shoulderPos = _shoulder.position;

        Vector3 shoulderToTarget = targetPos - shoulderPos;
        float distanceToTarget = shoulderToTarget.magnitude;

        // Prevent division by zero and singularity when hand is too close to shoulder
        if (distanceToTarget < 8f)
        {
            shoulderToTarget = _singularityFallbackDirection; // default to pointing down if exactly on shoulder
            distanceToTarget = 8f;
        }

        // Prevent hyper-extension
        float totalArmLength = _upperArmLength + _lowerArmLength;
        if (distanceToTarget > totalArmLength)
        {
            distanceToTarget = totalArmLength * 0.999f;
            targetPos = shoulderPos + (shoulderToTarget.normalized * distanceToTarget);
        }

        // Prevent impossible short distances (triangle inequality)
        float minArmLength = Mathf.Abs(_upperArmLength - _lowerArmLength);
        if (distanceToTarget < minArmLength)
        {
            distanceToTarget = Mathf.Max(minArmLength, 0.001f);
        }

        // Law of Cosines to find interior angles
        // c^2 = a^2 + b^2 - 2ab * cos(C)
        float a = _upperArmLength;
        float b = _lowerArmLength;
        float c = distanceToTarget;

        float shoulderAngle = Mathf.Acos(Mathf.Clamp((c * c + a * a - b * b) / (2 * c * a), -1f, 1f)) * Mathf.Rad2Deg;
        float elbowAngle = Mathf.Acos(Mathf.Clamp((a * a + b * b - c * c) / (2 * a * b), -1f, 1f)) * Mathf.Rad2Deg;

        // Plane normal for the bend
        Vector3 polePosition = _poleTarget != null ? _poleTarget.position : shoulderPos + Vector3.down;
        Vector3 planeNormal = Vector3.Cross(targetPos - shoulderPos, polePosition - shoulderPos).normalized;
        if (planeNormal.sqrMagnitude < 0.001f)
        {
            planeNormal = Vector3.Cross(targetPos - shoulderPos, Vector3.up).normalized;
        }

        // --- Axis-Independent Rotation ---
        
        // 1. Point shoulder toward target (using its current elbow as reference)
        Vector3 currentUpperDir = (_elbow.position - _shoulder.position).normalized;
        if (currentUpperDir.sqrMagnitude < 0.001f) currentUpperDir = _shoulder.forward; // fallback
        
        Vector3 desiredUpperDir = shoulderToTarget.normalized;
        
        // Rotate shoulder so currentUpperDir aligns with desiredUpperDir
        Quaternion targetRotation = Quaternion.FromToRotation(currentUpperDir, desiredUpperDir) * _shoulder.rotation;
        _shoulder.rotation = targetRotation;

        // 2. Apply the bend angle to the shoulder
        Vector3 bendAxis = Vector3.Cross(desiredUpperDir, planeNormal).normalized;
        _shoulder.rotation = Quaternion.AngleAxis(shoulderAngle, bendAxis) * _shoulder.rotation;

        // Force the elbow's position just in case it is not a child of the shoulder in the hierarchy
        Vector3 newUpperDir = Quaternion.AngleAxis(shoulderAngle, bendAxis) * desiredUpperDir;
        _elbow.position = _shoulder.position + newUpperDir * _upperArmLength;

        // 3. Point the elbow toward the target
        Transform handRef = _hand;
        if (handRef == null && _elbow.childCount > 0) handRef = _elbow.GetChild(0);

        Vector3 currentLowerDir;
        if (handRef != null) 
            currentLowerDir = (handRef.position - _elbow.position).normalized;
        else 
            currentLowerDir = _elbow.forward; // best guess
            
        if (currentLowerDir.sqrMagnitude > 0.001f)
        {
            Vector3 desiredLowerDir = (targetPos - _elbow.position).normalized;
            _elbow.rotation = Quaternion.FromToRotation(currentLowerDir, desiredLowerDir) * _elbow.rotation;
        }

        // Force the hand's position just in case it is not a child of the elbow
        if (_hand != null)
        {
            _hand.position = _elbow.position + (targetPos - _elbow.position).normalized * _lowerArmLength;
        }
    }
}
