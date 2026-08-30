using UnityEngine;

public interface IPickupable
{
    void SetPickedUp(bool state);
    void Launch(Vector3 velocity);
    Transform GetTransform();
    bool CanBePickedUpByBoss();
    Vector3 GetVelocity();
}
