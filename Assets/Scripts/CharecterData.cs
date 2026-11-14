using UnityEngine;

[CreateAssetMenu(fileName = "NewCharacterData", menuName = "Character/Data")]
public class CharacterData : ScriptableObject
{
    public string characterName;
    [Tooltip(" name text ")]
    public string characterTitle;
    public RuntimeAnimatorController animatorController;

    [Header(" Roster Visuals")]
    public Sprite gridIcon;         // Small square face image for the selection grid
    public Sprite massivePreview;   // Huge vertical half-body cutout artwork

    // 🟢 CHANGED: These now act as your starting "Level 1" defaults!
    [Header(" Starting Level 1 Stats")]
    [Range(0, 250)][SerializeField] private float baseAttackPower = 100f;
    [Range(0, 250)][SerializeField] private float baseDefensePower = 100f;
    [Range(0, 250)][SerializeField] private float baseMaxHealth = 100f;
    [Range(0, 200)][SerializeField] private float baseMaxMusou = 100f;

    [Header("Combat Profile")]
    [Tooltip("The unique weapon reach for this character. Spear/Staff users should have higher values, while sword users have smaller values.")]
    [Range(0.5f, 4f)]
    public float uniqueAttackRadius = 1.5f;

    [Header("Movement Metrics")]
    [Tooltip("How fast this specific officer runs across the battlefield grid")]
    public float moveSpeed = 5f;

    // 🔥 THE PERSISTENT BONUS STAT BLOCKS:
    // These hidden variables accumulate all items collected mid-battle permanently!
    [Header("Saves Permanently (Do Not Edit)")]
    public float permanentHealthBonus = 0f;
    public float permanentAttackBonus = 0f;
    public float permanentDefenseBonus = 0f;
    public float permanentMusouBonus = 0f;

    // 🔥 THE COMPREHENSIVE MATHEMATICAL PROPERTY WRAPPERS:
    // These add your permanent bonuses straight to your base numbers.
    // This is what your UI and Spawner scripts read so stats match up perfectly!
    public float maxHealth => baseMaxHealth + permanentHealthBonus;
    public float attackPower => baseAttackPower + permanentAttackBonus;
    public float defensePower => baseDefensePower + permanentDefenseBonus;

    public float maxMusouCapacity => Mathf.Min(baseMaxMusou + permanentMusouBonus);

    [Header("🏹 Modular Ranged Weapons Data (Musou)")]
    [Tooltip("Check this box if this specific character utilizes ranged projectiles during their ultimate flurry execution blocks!")]
    public bool isMusouRangedUnit = false;

    [Tooltip("The designated projectile asset prefab layout card (arrow, fireball, blade wave) for this character profile sheet.")]
    public GameObject musouProjectileAssetPrefab;

    [Tooltip("How many projectiles fire simultaneously during a Musou volley.")]
    [Range(1, 15)] public int musouProjectileCount = 3;

    [Tooltip("Total fan-fire spread angle in degrees for Musou projectiles.")]
    public float musouSpreadArcAngle = 30f;

    [Tooltip("Sideways starting gap spacing between spawned Musou projectiles.")]
    public float musouSpawnSeparation = 0.25f;

    [Tooltip("The baseline flight travel velocity tracking metrics for this projectile weapon.")]
    public float projectileMovementSpeedScalar = 12.0f;

    [Header("🏹 Charge Attack Projectile Options")]
    [Tooltip("Check whichever Charge attacks should fire projectiles instead of melee sweeps.")]
    public bool charge1IsProjectile = false;
    public bool charge2IsProjectile = false;
    public bool charge3IsProjectile = false;
    public bool charge4IsProjectile = false;
    public bool charge5IsProjectile = false;

    [Tooltip("Optional projectile prefab for Charge attacks. Leaves empty to reuse the Musou projectile prefab.")]
    public GameObject chargeProjectileAssetPrefab;

    [Tooltip("How many projectiles fire simultaneously on a Charge attack.")]
    [Range(1, 15)] public int chargeProjectileCount = 3;

    [Tooltip("Total fan-fire spread angle in degrees for Charge projectiles.")]
    public float chargeSpreadArcAngle = 25f;

    [Tooltip("Sideways starting gap spacing between spawned Charge projectiles.")]
    public float chargeSpawnSeparation = 0.25f;

    [Tooltip("Flight speed for Charge attack projectiles.")]
    public float chargeProjectileSpeed = 12.0f;

    // 🟢 DEVELOPMENT TOOL: Call this to completely wipe progress back to level 1 defaults
    public void ResetCharacterProgression()
    {
        permanentHealthBonus = 0f;
        permanentAttackBonus = 0f;
        permanentDefenseBonus = 0f;
        permanentMusouBonus = 0f;
    }
}
