using UnityEngine;
using UnityEngine.UI;

public class PlayerHealthBar : HealthBar
{
    [SerializeField] private Character _character;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private Slider manaSlider;
    [SerializeField] private Slider staminaSlider;
    [SerializeField] private bool initialized;

    public override void Initialize(Character character)
    {
        _character = character;

        healthSlider.maxValue = _character.stats.GetStat(StatType.Health).maxValue;
        healthSlider.value = _character.stats.GetStat(StatType.Health).currentValue;

        manaSlider.maxValue = _character.stats.GetStat(StatType.Mana).maxValue;
        manaSlider.value = _character.stats.GetStat(StatType.Mana).currentValue;

        staminaSlider.maxValue = _character.stats.GetStat(StatType.Stamina).maxValue;
        staminaSlider.value = _character.stats.GetStat(StatType.Stamina).currentValue;

        initialized = true;
        _character.stats.UpdatedStats += UpdateValues;
    }
    
    public override void UpdateValues()
    {
        if (!initialized) return;

        healthSlider.maxValue = _character.stats.GetStat(StatType.Health).maxValue;
        healthSlider.value = _character.stats.GetStat(StatType.Health).currentValue;

        manaSlider.maxValue = _character.stats.GetStat(StatType.Mana).maxValue;
        manaSlider.value = _character.stats.GetStat(StatType.Mana).currentValue;

        staminaSlider.maxValue = _character.stats.GetStat(StatType.Stamina).maxValue;
        staminaSlider.value = _character.stats.GetStat(StatType.Stamina).currentValue;
    }

    private void OnDisable()
    {
        if (initialized)
        {
            _character.stats.UpdatedStats -= UpdateValues;
        }
    }
}
