using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "CharacterData", menuName = "Scriptable Objects/CharacterData")]
public class CharacterData : ScriptableObject
{
    public List<AttackDefinition> attacks;
    public string characterName;
    public BaseStats baseStats;
    public CharacterType characterType;
    public CharacterModel characterModel;
    public AIBrain brain;
    public int xpReward = 10; // Quantidade de XP concedida ao jogador ao derrotar este personagem
    public XPContainer xPCointainer;
}