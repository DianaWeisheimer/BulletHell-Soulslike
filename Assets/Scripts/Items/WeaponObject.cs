using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum WeaponSoundType { Sword, HeavySword }

public class WeaponObject : ItemObject
{
    [Header("Components")]
    private LockonHandler _lockonHandler;
    public ParticleSystem particle;
    public ParticleSystem hitParticle;
    public ParticleSystem critHitParticle;
    public WeaponSoundType soundType;

    [Header("Damage Override")]
    public bool overrideDamage;
    public Vector2 damageOverride;
    public ProjectileSpawn projectileSpawn;
    public AttackExecutor attackExecutor;
    public AttackDefinition attackDefinition;

    [Header("Hit Detection")]
    [SerializeField] private Transform[] hitPoints; // pontos ao longo da arma
    [SerializeField] private float hitRadius = 0.1f;
    [SerializeField] private LayerMask hurtBoxLayer;
    [SerializeField] private LayerMask obstacleLayer;

    private bool _attacking;
    private Vector3[] _prevPositions;
    private readonly HashSet<Character> _hitTargets = new();
    [SerializeField] private AttackStack _currentAttackStack;

    [SerializeField] private Character _character;
    [SerializeField] private InventorySlot _item;

    public override void OnInstantiate(Character character, InventorySlot item)
    {
        attackExecutor.Initialize(character, character.model.animationEvents);
        _character = character;
        _item = item;
        if (character.type == CharacterType.Player)
            _lockonHandler = character.core.GetComponent<MovementTypeGround>()._lockonHandler;
    }
#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (hitPoints == null) return;

        Gizmos.color = Color.blue;

        foreach (var p in hitPoints)
        {
            if (p == null) continue;

            Gizmos.DrawWireSphere(p.position, hitRadius);
        }

        // desenha linhas entre os pontos (forma da arma)
        Gizmos.color = Color.cyan;

        for (int i = 0; i < hitPoints.Length - 1; i++)
        {
            if (hitPoints[i] == null || hitPoints[i + 1] == null) continue;

            Gizmos.DrawLine(hitPoints[i].position, hitPoints[i + 1].position);
        }
    }
#endif
    private void Update()
    {
#if UNITY_EDITOR
        if (hitPoints != null)
        {
            foreach (var p in hitPoints)
            {
                DebugDrawSphere(p.position, hitRadius, Color.blue);
            }
        }
#endif
        if (!_attacking || hitPoints == null || hitPoints.Length == 0)
            return;

        for (int i = 0; i < hitPoints.Length; i++)
        {
            Vector3 current = hitPoints[i].position;
            Vector3 prev = _prevPositions[i];

            Vector3 dir = current - prev;
            float distance = dir.magnitude;

            if (distance > 0.001f)
            {
                var hits = Physics.SphereCastAll(
                    prev,
                    hitRadius,
                    dir.normalized,
                    distance,
                    hurtBoxLayer
                );

                bool hitSomething = hits.Length > 0;

                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

                foreach (var hit in hits)
                {
                    int layerMask = 1 << hit.collider.gameObject.layer;

                    // Obstáculo na frente → para tudo
                    if ((layerMask & obstacleLayer) != 0)
                    {
#if UNITY_EDITOR
                        Debug.DrawLine(prev, hit.point, Color.magenta, 0.2f);
#endif
                        break;
                    }

                    // Inimigo
                    if ((layerMask & hurtBoxLayer) != 0)
                    {
                        var hurtBox = hit.collider.GetComponent<HurtBox>();

                        if (hurtBox != null && !_hitTargets.Contains(hurtBox.character))
                        {
                            ProcessHit(hit);
                        }
                    }
                }


#if UNITY_EDITOR
                // Linha do movimento (branca ou vermelha se acertou algo)
                Debug.DrawLine(prev, current, hitSomething ? Color.red : Color.white, 0.1f);

                // Esferas nas extremidades
                DebugDrawSphere(prev, hitRadius, Color.cyan);
                DebugDrawSphere(current, hitRadius, Color.cyan);
#endif
            }

            _prevPositions[i] = current;
        }
    }

#if UNITY_EDITOR
    private void DebugDrawSphere(Vector3 center, float radius, Color color)
    {
        int segments = 12;
        float step = 360f / segments;

        for (int i = 0; i < segments; i++)
        {
            float a1 = Mathf.Deg2Rad * (i * step);
            float a2 = Mathf.Deg2Rad * ((i + 1) * step);

            // XY
            Debug.DrawLine(
                center + new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0) * radius,
                center + new Vector3(Mathf.Cos(a2), Mathf.Sin(a2), 0) * radius,
                color, 0.1f);

            // XZ
            Debug.DrawLine(
                center + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * radius,
                center + new Vector3(Mathf.Cos(a2), 0, Mathf.Sin(a2)) * radius,
                color, 0.1f);

            // YZ
            Debug.DrawLine(
                center + new Vector3(0, Mathf.Cos(a1), Mathf.Sin(a1)) * radius,
                center + new Vector3(0, Mathf.Cos(a2), Mathf.Sin(a2)) * radius,
                color, 0.1f);
        }
    }
#endif


    private bool HasObstacleBetween(Vector3 origin, Vector3 destination)
    {
        Vector3 dir = destination - origin;
        float distance = dir.magnitude;

        bool blocked = Physics.Raycast(origin, dir.normalized, distance, obstacleLayer);

#if UNITY_EDITOR
        Debug.DrawLine(origin, destination, blocked ? Color.magenta : Color.green, 0.2f);
#endif

        return blocked;
    }

    public void StartAttack(AttackStack stack)
    {
        if(_lockonHandler.lockedTarget)
        {
            SpawnProjectile(stack.damages, _lockonHandler.lockOnTarget);
        }

        else
        {
            SpawnProjectile(stack.damages, null);
        }

        _currentAttackStack = stack;
        _hitTargets.Clear();

        _prevPositions = new Vector3[hitPoints.Length];

        for (int i = 0; i < hitPoints.Length; i++)
            _prevPositions[i] = hitPoints[i].position;

        _attacking = true;
    }

    public void StopAttack()
    {
        _attacking = false;
        _hitTargets.Clear();
    }

    private void SpawnProjectile(float[] damages, Transform target)
    {
        var data = projectileSpawn.projectileData;

        var stack = new AttackStack();
        stack.SetValues(
            _character,
            DamageType.Physical,
            damages,
            bypassIFrames: false);

        Vector3 spawnPos = transform.position
            + transform.TransformDirection(projectileSpawn.spawnOffset);
        var projectile = Instantiate(data.prefab, spawnPos, _character.model.transform.rotation);

        if (target) { 
            Vector3 dir = (target.position - spawnPos).normalized;
            projectile.transform.rotation = Quaternion.LookRotation(dir);
        }
        projectile.Initialize(stack, data);
    }

    private void ProcessHit(RaycastHit hit)
    {
        var hurtBox = hit.collider.GetComponent<HurtBox>();
        if (hurtBox == null) return;
        if (_hitTargets.Contains(hurtBox.character)) return;

        if (HasObstacleBetween(hit.point, hurtBox.transform.position))
            return;

        _hitTargets.Add(hurtBox.character);
        hurtBox.ReceiveHit(_currentAttackStack);

#if UNITY_EDITOR
        Debug.DrawLine(hit.point, hurtBox.transform.position, Color.yellow, 0.3f);
#endif
    }

    public override void Use() => StartAttack(_currentAttackStack);
    public override void CancelUse() => StopAttack();

    public virtual AttackStack CalculateDamage(
        InventorySlot item = null, Character attacker = null,
        int damageBonus = 0, float damageMultiplier = 0)
    {
        item ??= _item;
        attacker ??= _character;

        if (item?.item == null)
        {
            Debug.LogWarning("[WeaponObject] CalculateDamage chamado com item nulo.");
            return null;
        }

        if (item.item is not WeaponItem weaponItem)
        {
            Debug.LogError($"[WeaponObject] Item '{item.item.itemName}' nao e um WeaponItem.");
            return null;
        }

        float multiplier = 1f + damageMultiplier / 100f;
        float basePhysical = overrideDamage
            ? Random.Range(damageOverride.x, damageOverride.y)
            : Random.Range(weaponItem.physicalDamage.x, weaponItem.physicalDamage.y);

        float physicalDamage = basePhysical * multiplier + damageBonus;
        physicalDamage = ApplyStatScaling(physicalDamage, weaponItem, attacker);

        bool crit = Random.Range(0, 100) < weaponItem.critChance;
        float[] damages = { physicalDamage, 0f };

        if (crit) damages = ApplyCriticalDamage(damages);

        var stack = new AttackStack();
        stack.SetValues(
            attacker,
            DamageType.Physical,
            damages,
            bypassIFrames: false,
            hitParticle: crit ? critHitParticle : hitParticle);

        _currentAttackStack = stack;
        return stack;
    }

    private float ApplyStatScaling(float damage, WeaponItem weaponItem, Character attacker)
    {
        float str = attacker.stats.GetStat(StatType.Strength).maxValue;
        float dex = attacker.stats.GetStat(StatType.Dexterity).maxValue;

        float strengthBonus = damage * (str / 100f * weaponItem.scaleStrength);
        float dexterityBonus = damage * (dex / 100f * weaponItem.scaleDexterity);

        return damage + strengthBonus + dexterityBonus;
    }

    private float[] ApplyCriticalDamage(float[] damages)
    {
        var result = new float[damages.Length];
        for (int i = 0; i < damages.Length; i++)
            result[i] = damages[i] * 2f;
        return result;
    }

    private void SpawnHitParticle(Vector3 point, Vector3 normal)
    {
        if (_currentAttackStack?.hitParticle == null) return;
        Instantiate(_currentAttackStack.hitParticle, point, Quaternion.LookRotation(normal));
    }

    private void PlayAudio() { }
}