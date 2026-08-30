using UnityEngine;

public class VRPlayerBody : MonoBehaviour
{
    [SerializeField] private Transform _headset;
    [SerializeField] private Transform _locomotionRoot;

    private float _halfHeight;
    private float _locomotionHalfHeight;
    private bool _locomotionHeightCalculated;

    private void Awake()
    {
        Renderer modelRenderer = GetComponentInChildren<Renderer>();
        if (modelRenderer != null)
        {
            _halfHeight = modelRenderer.bounds.size.y / 2f;
        }
    }

    private void Update()
    {
        if (_headset != null)
        {
            Vector3 targetPosition = _headset.position;
            
            if (_locomotionRoot != null)
            {
                targetPosition.y = _locomotionRoot.position.y + _halfHeight;
            }
            else
            {
                targetPosition.y = Mathf.Max(_halfHeight, targetPosition.y);
            }
            
            transform.position = targetPosition;

            Vector3 targetEuler = _headset.eulerAngles;
            transform.rotation = Quaternion.Euler(0f, targetEuler.y, 0f);
        }
    }
}
