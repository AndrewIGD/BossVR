using UnityEngine;

public class Knight : AbstractPlayer
{
    protected override void PerformSpell()
    {
        if (BodyAnimator != null)
        {
            BodyAnimator.SetTrigger("shield");
        }
    }

    protected override void PerformAttack()
    {
        base.PerformAttack();
        
        Sword sword = GetComponentInChildren<Sword>();
        if (sword != null)
        {
            sword.ClearHitList();
        }
    }
}
