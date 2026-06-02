using System.Collections;
using UnityEngine;

/// <summary>
/// Substate de ground pound — pulo seguido de impacto AoE.
///
/// Fases do ataque:
///   1. Animação de pulo (aguarda Animation Event OnGroundPound)
///   2. Ao pousar: spawna slashes radiais imediatamente
///   3. Após slashDelay: spawna donut expansivo
///   4. Emite AttackTimeout após duração total
/// </summary>
[CreateAssetMenu(menuName = "AI/Combat/GroundPound")]
public class GroundPoundSubState : AICombatSubState
{
    [Header("Animação")]
    [Tooltip("Trigger no Animator para iniciar o pulo.")]
    public string jumpAnimationTrigger = "GroundPound";

    [Header("Slashes Radiais")]
    public bool spawnRadialSlashes = true;
    [Tooltip("Índice do AttackDefinition para os slashes.")]
    public int slashDefinitionIndex = 0;
    [Tooltip("Quantos slashes em 360°.")]
    public int slashCount = 8;

    [Header("Donut AoE")]
    public bool spawnDonut = true;
    public AoEDonut donutPrefab;
    [Tooltip("Dano base do donut (sem scaling).")]
    public float donutDamage = 20f;
    public float donutPoiseDamage = 30f;
    [Tooltip("Delay entre o pouso e o spawn do donut.")]
    public float donutDelay = 0.15f;

    [Header("Timing")]
    [Tooltip("Tempo máximo aguardando o pouso antes de forçar saída.")]
    public float maxDuration = 4f;

    // ── Estado interno ────────────────────────────────────────────────────────

    private float _enterTime;
    private bool _hasLanded;

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    public override void OnEnter()
    {
        _enterTime = Time.time;
        _hasLanded = false;

        brain.agent.isStopped = true;

        // Toca animação de pulo
        animator.SetTrigger(jumpAnimationTrigger);

        // Inscreve no Animation Event de pouso
        brain.characterModel.animationEvents.GroundPound += OnGroundPound;
    }

    public override void Tick()
    {
        // Failsafe — sai se demorar demais
        if (!_hasLanded && Time.time >= _enterTime + maxDuration)
        {
            brain.characterModel.animationEvents.GroundPound -= OnGroundPound;
            Emit(SubstateSignal.AttackTimeout);
        }
    }

    public override void OnExit()
    {
        brain.agent.isStopped = false;
        brain.characterModel.animationEvents.GroundPound -= OnGroundPound;
    }

    // ── Pouso ─────────────────────────────────────────────────────────────────

    /// <summary>
    /// Chamado pelo AnimationEvent no frame do impacto.
    /// </summary>
    private void OnGroundPound()
    {
        if (_hasLanded) return;
        _hasLanded = true;

        if (spawnRadialSlashes) ExecuteRadialSlashes();
        if (spawnDonut) brain.RunCoroutine(SpawnDonutDelayed());

        brain.agent.isStopped = false;
        Emit(SubstateSignal.GroundPoundTimeout);
    }

    // ── Slashes radiais ───────────────────────────────────────────────────────

    private void ExecuteRadialSlashes()
    {
        var attacks = brain.core.characterData.attacks;
        if (attacks == null || slashDefinitionIndex >= attacks.Count) return;

        brain.attackExecutor.ExecuteHorizontalSpread(
            attacks[slashDefinitionIndex],
            slashCount,
            360f);
    }

    // ── Donut ─────────────────────────────────────────────────────────────────

    private IEnumerator SpawnDonutDelayed()
    {
        yield return new WaitForSeconds(donutDelay);

        if (donutPrefab == null) yield break;

        // Monta o stack com dano do donut
        float[] damages = { donutDamage, 0f };
        var stack = new AttackStack();
        stack.SetValues(
            brain.core.character,
            DamageType.Physical,
            damages,
            bypassIFrames: false);

        // Spawna no chão na posição do inimigo
        Vector3 groundPos = new Vector3(
            brain.transform.position.x,
            0f,
            brain.transform.position.z);

        var donut = Object.Instantiate(donutPrefab, groundPos, Quaternion.identity);
        donut.Initialize(stack);
    }
}