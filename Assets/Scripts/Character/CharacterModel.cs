using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations.Rigging;

[System.Serializable]
public class CharacterModel : MonoBehaviour
{
    // ── Referências ───────────────────────────────────────────────────────────

    [Header("Components")]
    public Animator animator;
    public AnimationEvents animationEvents;
    public AISensor sensor;

    [Header("Weapon Attach Points")]
    // handPos[0] = RightHand, handPos[1] = LeftHand — índice espelha EquipSlots
    public List<Transform> handPos;
    public List<WeaponObject> equippedWeapons = new List<WeaponObject>(new WeaponObject[2]);
    public Transform lockOnTarget;

    [Header("Hurtbox")]
    [SerializeField] private HurtBox _hurtBox;

    [Header("Animation Rigging")]
    public Transform aimTarget;
    [SerializeField] private Rig _upperBodyRig;

    [Header("Audio")]
    public AudioClip walkSound;

    // Referências injetadas pelo CharacterCore no Initialize
    private Character _character;
    private CharacterCore _core;

    // ── Inicialização ─────────────────────────────────────────────────────────

    /// <summary>
    /// Chamado pelo CharacterCore após Character.Initialize().
    /// Necessário para o HurtBox saber a qual Character pertence.
    /// </summary>
    public void Initialize(Character character, CharacterCore core)
    {
        _character = character;
        _core = core;

        if (_hurtBox != null)
            _hurtBox.Initialize(character, core);
        else
            Debug.LogWarning($"[CharacterModel] HurtBox não configurado em {name}.");
    }

    // ── Armas ─────────────────────────────────────────────────────────────────

    public void AttachWeapon(Item item, EquipSlots slot)
    {
        if (item is not WeaponItem weaponItem) return;
        if (weaponItem.weaponObject == null)
        {
            Debug.LogWarning($"[CharacterModel] WeaponItem '{item.itemName}' não tem weaponObject configurado.");
            return;
        }

        int index = (int)slot;
        if (index >= handPos.Count)
        {
            Debug.LogWarning($"[CharacterModel] handPos não tem índice {index} para o slot {slot}.");
            return;
        }

        // Desequipa o que estava antes, se houver
        if (equippedWeapons[index] != null)
            DetachWeapon(slot);

        Transform attach = handPos[index];
        GameObject weaponGO = Instantiate(
            weaponItem.weaponObject.gameObject,
            attach.position,
            attach.rotation,
            attach);

        weaponGO.transform.localPosition = Vector3.zero;
        weaponGO.transform.localRotation = Quaternion.identity;

        var weaponObj = weaponGO.GetComponent<WeaponObject>();

        // Cria um InventorySlot temporário para passar para OnInstantiate
        var tempSlot = new InventorySlot(item, 1);
        weaponObj.OnInstantiate(_character, tempSlot);

        equippedWeapons[index] = weaponObj;
    }

    public void DetachWeapon(EquipSlots slot)
    {
        int index = (int)slot;
        if (equippedWeapons[index] == null) return;

        Destroy(equippedWeapons[index].gameObject);
        equippedWeapons[index] = null;
    }

    public WeaponObject GetWeapon(EquipSlots slot) => equippedWeapons[(int)slot];

    // ── Animation Rigging ─────────────────────────────────────────────────────

    public void EnableAim()
    {
        if (_upperBodyRig == null) return;
        StartCoroutine(SmoothRigTransition(1f, 0.2f));
    }

    public void DisableAim()
    {
        if (_upperBodyRig == null) return;
        StartCoroutine(SmoothRigTransition(0f, 0.2f));
    }

    private IEnumerator SmoothRigTransition(float targetWeight, float duration)
    {
        float start = _upperBodyRig.weight;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            _upperBodyRig.weight = Mathf.Lerp(start, targetWeight, elapsed / duration);
            yield return null;
        }

        _upperBodyRig.weight = targetWeight;
    }

    // ── Unity callbacks ───────────────────────────────────────────────────────

    private void Start()
    {
        // Fallback: encontra handPos por nome se não configurados no Inspector
        if (handPos == null || handPos.Count == 0)
        {
            handPos = new List<Transform>();
            foreach (Transform child in GetComponentsInChildren<Transform>())
            {
                if (child.gameObject.name.Contains("HandPos"))
                    handPos.Add(child);
            }
        }
    }

    internal Transform GetLockOnTarget()
    {
        return lockOnTarget;
    }
}