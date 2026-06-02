using UnityEditor.Playables;
using UnityEngine;

/// <summary>
/// Base para todos os SOs de habilidade.
/// Cada tipo de habilidade cria seu próprio SO derivado com dados específicos.
/// </summary>
public abstract class AbilitySO : ScriptableObject
{
    [Header("Identidade")]
    public string abilityName;
    public Sprite icon;
    [TextArea] public string description;

    [Header("Custo")]
    public float healthCost;
    public float manaCost;
    public float staminaCost;

    [Header("Timing")]
    [Tooltip("Tempo de recarga em segundos.")]
    public float cooldown = 3f;

    [Tooltip("Duração do efeito. 0 = instantâneo. -1 = até cancelar (toggle).")]
    public float duration = 0f;

    /// <summary>
    /// Cada SO derivado instancia a classe de habilidade correta.
    /// O compilador garante que o tipo está certo — sem reflection, sem strings.
    /// </summary>
    public abstract Ability CreateAbility();
}