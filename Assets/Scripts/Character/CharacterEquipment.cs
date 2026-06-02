using System;
using System.Collections.Generic;
using UnityEngine;

public enum EquipSlots
{
    RightHand,
    LeftHand,
    Head,
    Body,
    Accessory1,
    Accessory2
}
/// <summary>
/// Gerencia os slots de equipamento de uma entidade.
///
/// RESPONSABILIDADES:
///   - Equipar e desequipar itens nos slots corretos
///   - Instanciar/destruir modelos de arma no CharacterModel
///   - Notificar outros sistemas via OnEquipmentChanged
///
/// NÃO PERTENCE AQUI:
///   - Recalcular stats            → CharacterStats (escuta OnEquipmentChanged)
///   - Atualizar UI                → UIManager (escuta OnEquipmentChanged)
///   - Validar se o item pode ser equipado pelo personagem → CharacterInventory ou regra de negócio externa
/// </summary>
[System.Serializable]
public class CharacterEquipment
{
    // ── Evento central ────────────────────────────────────────────────────────

    /// <summary>
    /// Disparado sempre que qualquer slot muda.
    /// CharacterStats, UI e qualquer outro sistema interessado devem se inscrever aqui.
    /// </summary>
    public event Action OnEquipmentChanged;

    // ── Slots de equipamento ──────────────────────────────────────────────────

    [SerializeField] private InventorySlot _rightHand;
    [SerializeField] private InventorySlot _leftHand;
    [SerializeField] private InventorySlot _head;
    [SerializeField] private InventorySlot _body;
    [SerializeField] private InventorySlot _accessory1;
    [SerializeField] private InventorySlot _accessory2;
    // Leitura pública — escrita só via Equip/Unequip
    public InventorySlot RightHand => _rightHand;
    public InventorySlot LeftHand => _leftHand;
    public InventorySlot Head => _head;
    public InventorySlot Body => _body;
    public InventorySlot Accessory1 => _accessory1;
    public InventorySlot Accessory2 => _accessory2;

    // Mapa interno para acesso por enum — evita switch/if em cadeia
    private Dictionary<EquipSlots, InventorySlot> _slots;

    // ── Contexto ──────────────────────────────────────────────────────────────

    private Character _character;

    // ── Inicialização ─────────────────────────────────────────────────────────

    public void Initialize(Character character)
    {
        _character = character;

        _slots = new Dictionary<EquipSlots, InventorySlot>
        {
            { EquipSlots.RightHand,  _rightHand  },
            { EquipSlots.LeftHand,   _leftHand   },
            { EquipSlots.Head,       _head        },
            { EquipSlots.Body,       _body        },
            { EquipSlots.Accessory1, _accessory1  },
            { EquipSlots.Accessory2, _accessory2  },
        };
    }

    // ── Equipar / Desequipar ──────────────────────────────────────────────────

    /// <summary>
    /// Equipa um item num slot.
    /// Se já houver um item no slot, ele é desequipado antes.
    /// </summary>
    public void EquipItem(InventorySlot incoming, EquipSlots slot)
    {
        if (!_slots.TryGetValue(slot, out InventorySlot target))
        {
            Debug.LogWarning($"[CharacterEquipment] Slot '{slot}' não encontrado em {_character.characterName}.");
            return;
        }

        // Desequipa o que estava antes sem disparar o evento ainda
        if (target.item != null)
            UnequipInternal(slot, target, notify: false);

        // Equipa o novo item
        target.item = incoming.item;

        // Instancia modelo visual no CharacterModel se aplicável
        if (IsWeaponSlot(slot))
            _character.model.AttachWeapon(incoming.item, slot);

        OnEquipmentChanged?.Invoke();
    }

    /// <summary>
    /// Remove o item de um slot.
    /// </summary>
    public void UnequipItem(EquipSlots slot)
    {
        if (!_slots.TryGetValue(slot, out InventorySlot target))
        {
            Debug.LogWarning($"[CharacterEquipment] Slot '{slot}' não encontrado em {_character.characterName}.");
            return;
        }

        if (target.item == null) return;

        UnequipInternal(slot, target, notify: true);
    }

    private void UnequipInternal(EquipSlots slot, InventorySlot target, bool notify)
    {
        if (IsWeaponSlot(slot))
            _character.model.DetachWeapon(slot);

        target.item = null;

        if (notify)
            OnEquipmentChanged?.Invoke();
    }

    // ── Consultas ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Retorna o slot pelo enum. Retorna null se não existir.
    /// </summary>
    public InventorySlot GetSlot(EquipSlots slot)
    {
        _slots.TryGetValue(slot, out var result);
        return result;
    }

    /// <summary>
    /// Retorna todos os bônus de stat somados dos itens equipados.
    /// Chamado pelo CharacterStats quando OnEquipmentChanged é disparado.
    /// </summary>
    public ItemStatBonus GetTotalStatBonuses()
    {
        var total = new ItemStatBonus();

        foreach (var slot in _slots.Values)
        {
            if (slot.item == null) continue;
            var bonus = slot.GetStatBonuses();
            if (bonus != null) total.AddBonus(bonus);
        }

        return total;
    }

    // ── Utilitários ───────────────────────────────────────────────────────────

    private static bool IsWeaponSlot(EquipSlots slot) =>
        slot == EquipSlots.RightHand || slot == EquipSlots.LeftHand;

    public bool HasItemInSlot(EquipSlots slot) =>
        _slots.TryGetValue(slot, out var s) && s.item != null;

    public override string ToString()
    {
        return $"R:{_rightHand.item?.name ?? "—"} " +
               $"L:{_leftHand.item?.name ?? "—"} " +
               $"H:{_head.item?.name ?? "—"} " +
               $"B:{_body.item?.name ?? "—"}";
    }
}