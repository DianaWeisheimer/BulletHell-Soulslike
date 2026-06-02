using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;

public class AISensor : MonoBehaviour
{
    public float detectionRadius = 15f;
    public float fovAngle = 120f;
    public Transform eyePoint;
    public LayerMask playerLayer;
    public LayerMask attackLayer;
    public LayerMask obstructionMask;
    public int raysToCast = 5;
    public List<GameObject> targets;
    public List<AttackStack> attacks;
    private int count;
    Collider[] playerColliders = new Collider[50];
    Collider[] attackColliders = new Collider[50];

    private bool PlayerInSight(Transform player)
    {
        Vector3 directionToPlayer = (player.position + Vector3.up * 1.0f) - eyePoint.position;
        float angleToPlayer = Vector3.Angle(eyePoint.forward, directionToPlayer);

        if (directionToPlayer.magnitude <= detectionRadius && angleToPlayer <= fovAngle / 2f)
        {
            // Multi-ray visibility check
            return HasLineOfSight(player);
        }
        return false;
    }

    public List<GameObject> ScanForPlayer()
    {
        count = Physics.OverlapSphereNonAlloc(transform.position, detectionRadius, playerColliders, LayerMask.GetMask("Player"), QueryTriggerInteraction.Collide);

        targets.Clear();
        for (int i = 0; i < count; ++i)
        {
            GameObject obj = playerColliders[i].gameObject;

            if (obj.CompareTag("Player") && PlayerInSight(obj.transform))
            {
                targets.Add(obj);
            }
        }

        return targets;
    }

    /*public List<AttackStack> ScanForAttack()
    {
        count = Physics.OverlapSphereNonAlloc(transform.position, detectionRadius, attackColliders, LayerMask.GetMask("Attack"), QueryTriggerInteraction.Collide);

        attacks.Clear();
        for (int i = 0; i < count; ++i)
        {
            AttackStack obj = attackColliders[i].GetComponent<AttackStack>();

            if (obj.CompareTag("Attack") && PlayerInSight(obj.transform))
            {
                attacks.Add(obj);
            }
        }

        return attacks;
    }*/

    private bool HasLineOfSight(Transform player)
    {
        Vector3[] samplePoints = GetPlayerSamplePoints(player);

        foreach (var point in samplePoints)
        {
            Vector3 direction = point - eyePoint.position;
            float distance = direction.magnitude;

            if (!Physics.Raycast(
                eyePoint.position,
                direction.normalized,
                out RaycastHit hit,
                distance,
                obstructionMask
            ))
            {
                return true;
            }

            if (hit.transform == player)
                return true;
        }

        return false;
    }

    // Sample various points on the player's body
    private Vector3[] GetPlayerSamplePoints(Transform player)
    {
        Vector3 center = player.position + Vector3.up * 1.2f;

        return new Vector3[]
        {
        center,                         // chest
        center + Vector3.up * 0.6f,     // head
        center + player.right * 0.5f,   // right
        center - player.right * 0.5f    // left
        };
    }
    public bool IsTargetVisible(GameObject target)
    {
        return targets.Contains(target);
    }
    private void OnDrawGizmos()
    {
        if (eyePoint == null) return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(eyePoint.position, detectionRadius);

        Vector3 forward = eyePoint.forward;
        Quaternion leftRayRotation = Quaternion.Euler(0, -fovAngle / 2f, 0);
        Quaternion rightRayRotation = Quaternion.Euler(0, fovAngle / 2f, 0);
        Vector3 leftRayDirection = leftRayRotation * forward;
        Vector3 rightRayDirection = rightRayRotation * forward;

        Gizmos.color = Color.red;
        Gizmos.DrawRay(eyePoint.position, leftRayDirection * detectionRadius);
        Gizmos.DrawRay(eyePoint.position, rightRayDirection * detectionRadius);
    }
}
