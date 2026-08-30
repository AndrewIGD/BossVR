using UnityEngine;
using UnityEngine.InputSystem;

public class HandAnimator : MonoBehaviour
{
    [SerializeField] private InputActionProperty _gripAction;
    [SerializeField] private InputActionProperty _triggerAction;

    private Animator _animator;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
    }

    private void Update()
    {
        if (_animator != null)
        {
            float gripValue = _gripAction.action != null ? _gripAction.action.ReadValue<float>() : 0f;
            float triggerValue = _triggerAction.action != null ? _triggerAction.action.ReadValue<float>() : 0f;

            _animator.SetFloat("Grip", gripValue);
            _animator.SetFloat("Trigger", triggerValue);
        }
    }
}
