using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AnimationEvents : MonoBehaviour
{
    public event Action<bool> Attack;
    public event Action<bool> FreezeMovement;
    public event Action<bool, bool> WeaponCollider;
    public event Action<bool, bool> WeaponTrail;
    public event Action<bool, bool> block;
    public event Action<bool> JumpObstacle;
    public event Action ApplyRootPosition;
    public event Action SwitchRightHand;
    public event Action EndAbility;
    public event Action Consume;
    public void FreezeMovementStart()
    {
        FreezeMovement?.Invoke(true);
    }

    public void FreezeMovementFinish()
    {
        FreezeMovement?.Invoke(false);
    }

    public void AttackStart()
    {
        Attack?.Invoke(false);
    }

    public void AttackFinish()
    {
        Attack?.Invoke(true);
    }

    public void RightHandWeaponColliderStart()
    {
        WeaponCollider?.Invoke(true, true);
    }

    public void RightHandWeaponColliderFinish()
    {
        WeaponCollider?.Invoke(false, true);
    }

    public void LeftHandWeaponColliderStart()
    {
        WeaponCollider?.Invoke(true, false);
    }

    public void LeftHandWeaponColliderFinish()
    {
        WeaponCollider?.Invoke(false, false);
    }
    public event Action rightHandWeaponShoot;
    public void RightHandWeaponShoot()
    {
        rightHandWeaponShoot?.Invoke();
    }

    public event Action<int> SpawnProjectile;

    public void OnSpawnProjectile(int index)
    {
        SpawnProjectile?.Invoke(index);
    }
    public event Action GroundPound;
    public void OnGroundPound()
    {
        GroundPound?.Invoke();
    }

    public event Action onExecuteSpecialAttack;
    public void ExecuteSpecialAttack()
    {
        onExecuteSpecialAttack?.Invoke();
    }

    public event Action<bool> aim;
    public void Aim(bool hehe)
    {
        aim?.Invoke(hehe);

    }
    public void JumpObstacleStart()
    {
        JumpObstacle?.Invoke(true);
    }

    public void JumpObstacleFinish()
    {
        JumpObstacle?.Invoke(false);
    }

    public event Action Footstep;
    public void PlayFootstep()
    {
        Footstep?.Invoke();
    }

    public void ApplyRoot()
    {
        ApplyRootPosition?.Invoke();
    }

    public void SwitchHand()
    {
        SwitchRightHand?.Invoke();
    }

    public void AbilityEnd()
    {
        EndAbility?.Invoke();
    }

    public void ConsumeItem()
    {
        Consume?.Invoke();
    }
}
