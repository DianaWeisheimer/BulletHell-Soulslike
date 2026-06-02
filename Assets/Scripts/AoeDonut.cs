using UnityEngine;

/// <summary>
/// Anel de dano que expande a partir de um ponto central no chão.
/// Spawna no momento do impacto e cresce até o raio máximo.
/// O player precisa pular para evitar — design intencional para complementar o JumpCounter.
/// </summary>
public class AoEDonut : MonoBehaviour
{
    [Header("Configuração")]
    public float innerRadius = 0.5f;   // raio interno — área segura no centro
    public float maxOuterRadius = 6f;     // raio externo máximo
    public float expandDuration = 1.2f;   // tempo para expandir do inner ao max
    public float lifetime = 1.5f;   // tempo total antes de destruir

    [Header("Visual")]
    [Tooltip("Mesh ou sprite do donut. Escale no eixo XZ para representar o raio.")]
    public Transform visualRoot;
    public ParticleSystem edgeParticle;   // partícula na borda que se expande

    // ── Estado ────────────────────────────────────────────────────────────────

    private AttackStack _stack;
    private float _currentOuterRadius;
    private float _startTime;
    private bool _initialized;

    // Evita acertar o mesmo character mais de uma vez por expansão
    private System.Collections.Generic.HashSet<Character> _hitTargets = new();

    // ── Inicialização ─────────────────────────────────────────────────────────

    public void Initialize(AttackStack stack)
    {
        _stack = stack;
        _startTime = Time.time;
        _initialized = true;

        _currentOuterRadius = innerRadius;

        Destroy(gameObject, lifetime);
    }

    // ── Loop ──────────────────────────────────────────────────────────────────

    private void Update()
    {
        if (!_initialized) return;

        float t = Mathf.Clamp01((Time.time - _startTime) / expandDuration);
        _currentOuterRadius = Mathf.Lerp(innerRadius, maxOuterRadius, t);

        UpdateVisual();
        CheckHits();
    }

    private void UpdateVisual()
    {
        if (visualRoot == null) return;

        // Escala o visual para representar o raio atual
        float scale = _currentOuterRadius * 2f;
        visualRoot.localScale = new Vector3(scale, visualRoot.localScale.y, scale);

        // Move a partícula de borda para o raio atual
        if (edgeParticle != null)
        {
            edgeParticle.transform.localPosition = Vector3.forward * _currentOuterRadius;
        }
    }

    private void CheckHits()
    {
        // Detecta colliders na camada Hurtbox dentro do anel
        Collider[] hits = Physics.OverlapSphere(transform.position, _currentOuterRadius,
            LayerMask.GetMask("Hurtbox"));

        foreach (var hit in hits)
        {
            var hurtBox = hit.GetComponent<HurtBox>();
            if (hurtBox == null) continue;
            if (_hitTargets.Contains(hurtBox.character)) continue;
            if (_stack.attacker == hurtBox.character) continue;

            // Checa se está fora do inner radius (o centro é safe)
            float dist = Vector3.Distance(
                new Vector3(transform.position.x, 0f, transform.position.z),
                new Vector3(hit.transform.position.x, 0f, hit.transform.position.z));

            if (dist < innerRadius) continue;

            _hitTargets.Add(hurtBox.character);
            hurtBox.ReceiveHit(_stack);
        }
    }
}