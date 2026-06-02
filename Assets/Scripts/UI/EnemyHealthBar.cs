using UnityEngine;
using UnityEngine.UI;

public class EnemyHealthBar : HealthBar
{
    [SerializeField] private Character _character;
    [SerializeField] private Slider _healthSlider;
    [SerializeField] private bool initialized = false;
    public override void Initialize(Character character)
    {
        Debug.Log("Initializing Enemy Health Bar Values");
        _character = character;

        _healthSlider.maxValue = _character.stats.GetStat(StatType.Health).maxValue;
        _healthSlider.value = _character.stats.GetStat(StatType.Health).currentValue;

        _character.stats.UpdatedStats += UpdateValues;

        initialized = true;
    }
    
    public override void UpdateValues()
    {
        if (!initialized)
        {
            return;
        }
        Debug.Log("no initialized");
        _healthSlider.maxValue = _character.stats.GetStat(StatType.Health).maxValue;
        _healthSlider.value = _character.stats.GetStat(StatType.Health).currentValue;
    }

    private void OnDisable()
    {
        if (initialized)
        {
            _character.stats.UpdatedStats -= UpdateValues;
        }
    }
}
