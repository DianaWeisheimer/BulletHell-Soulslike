using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class StatsPanel : MonoBehaviour
{
    private bool _opened;
    [SerializeField] private List<TextMeshProUGUI> _statsText;
    [SerializeField] private GameObject _group;
    [SerializeField] private CharacterCore _characterCore;

    void Start()
    {
        SetVisible(false);
    }

    // Update is called once per frame
    void Update()
    {
        if(_characterCore == null) return;

        _statsText[0].text = $"Health: {_characterCore.character.stats.GetStat(StatType.Health).maxValue}";
        _statsText[1].text = $"Stamina: {_characterCore.character.stats.GetStat(StatType.Stamina).maxValue}";
        _statsText[2].text = $"Mana: {_characterCore.character.stats.GetStat(StatType.Mana).maxValue}";
        _statsText[3].text = $"Vitality: {_characterCore.character.stats.GetStat(StatType.Vitality).maxValue}";
        _statsText[4].text = $"Endurance: {_characterCore.character.stats.GetStat(StatType.Endurance).maxValue}";
        _statsText[5].text = $"Arcane: {_characterCore.character.stats.GetStat(StatType.Arcane).maxValue}";
        _statsText[6].text = $"Strength: {_characterCore.character.stats.GetStat(StatType.Strength).maxValue}";
        _statsText[7].text = $"Dexterity: {_characterCore.character.stats.GetStat(StatType.Dexterity).maxValue}";
        _statsText[8].text = $"Lumen: {_characterCore.character.stats.GetStat(StatType.Lumen).maxValue}";
        _statsText[9].text = $"Umbra: {_characterCore.character.stats.GetStat(StatType.Umbra).maxValue}";
        _statsText[10].text = _characterCore.character.stats.GetXP().ToString();
    }

    public void Show()
    {
        _opened = !_opened;
        SetVisible(_opened);
    }

    private void SetVisible(bool visible)
    {
        _group.SetActive(visible);
        GetComponent<Image>().enabled = visible;

        RectTransform rectTransform = GetComponent<RectTransform>();

        if (visible)
        {
            rectTransform.sizeDelta = new Vector2(rectTransform.sizeDelta.x, 440);
        }

        else
        {
            rectTransform.sizeDelta = new Vector2(rectTransform.sizeDelta.x, 40);
        }
    }
}
