using System.Collections.Generic; // 🔥 REQUISITE SYSTEM GATEWAY FOR LIST STRUCTURES
using UnityEngine;
using UnityEngine.UI;

public class MoraleManager : MonoBehaviour
{
    public static MoraleManager Instance;

    [Header("Current Morale Scales (0 to 100)")]
    [Range(0f, 100f)] public float playerFactionMorale = 50f;
    [Range(0f, 100f)] public float enemyFactionMorale = 50f;

    [Header("🔥 Retro UI Layout Hooks")]
    [Tooltip("Drag your 'Player_Morale_Fill' Image component here!")]
    public Image playerMoraleFillImage;

    [Tooltip("How fast the UI line moves to its new position (Classic: 0.5f to 1.5f)")]
    public float uiSmoothSpeed = 0.5f;

    // Internal target value the UI image smoothly glides toward
    private float targetFillAmount = 0.5f;

    [HideInInspector]
    public List<MusouUnit> activeBattlefieldUnits = new List<MusouUnit>();

    public float EventMoraleLoss = 40f; // ◄── PUBLIC ADJUSTABLE SLIDER / INPUT!

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        if (playerMoraleFillImage != null)
        {
            targetFillAmount = playerFactionMorale / 100f;
            playerMoraleFillImage.fillAmount = targetFillAmount;
        }

        MusouUnit[] prePlacedUnits = FindObjectsByType<MusouUnit>(FindObjectsSortMode.None);
        for (int i = 0; i < prePlacedUnits.Length; i++)
        {
            if (prePlacedUnits[i] != null && !activeBattlefieldUnits.Contains(prePlacedUnits[i]))
            {
                activeBattlefieldUnits.Add(prePlacedUnits[i]);
            }
        }
    }

    private void Update()
    {
        // 🔥 THE RETRO SLIDE EFFECT: 
        // Smoothly glides the dividing line across the UI frame instead of snapping it instantly!
        if (playerMoraleFillImage != null && Mathf.Abs(playerMoraleFillImage.fillAmount - targetFillAmount) > 0.001f)
        {
            playerMoraleFillImage.fillAmount = Mathf.MoveTowards(
                playerMoraleFillImage.fillAmount,
                targetFillAmount,
                Time.deltaTime * uiSmoothSpeed
            );
        }
    }

    public void ChangeMorale(MusouUnit.Team scoringTeam, float amount)
    {
        if (scoringTeam == MusouUnit.Team.PlayerSide)
        {
            playerFactionMorale = Mathf.Min(100f, playerFactionMorale + amount);
            enemyFactionMorale = Mathf.Max(0f, enemyFactionMorale - amount);
        }
        else if (scoringTeam == MusouUnit.Team.EnemySide)
        {
            enemyFactionMorale = Mathf.Min(100f, enemyFactionMorale + amount);
            playerFactionMorale = Mathf.Max(0f, playerFactionMorale - amount);
        }

        targetFillAmount = playerFactionMorale / 100f;

        // Pull the live unit list from BattlefieldManager so promoted/spawned units are ALWAYS synced!
        List<MusouUnit> liveUnits = (BattlefieldManager.Instance != null)
            ? BattlefieldManager.Instance.activeUnits
            : activeBattlefieldUnits;

        if (liveUnits == null) return;

        for (int i = 0; i < liveUnits.Count; i++)
        {
            MusouUnit currentUnit = liveUnits[i];
            if (currentUnit != null && currentUnit.gameObject != null)
            {
                currentUnit.SyncIndividualWithGlobalMorale();
            }
        }
    }


    public float GetAdjustedAggression(MusouUnit.Team unitTeam, float baseAggression)
    {
        float activeBaseAggression = (baseAggression > 0.05f) ? baseAggression : 0.45f;

        float minAggressionCap = 0.35f; // Raised to keep test scenes aggressive!
        float maxAggressionCap = 0.85f;
        float difficultyMultiplier = 1.0f;

        DifficultyLevel currentDiff = DifficultyLevel.Normal;
        if (DifficultyManager.Instance != null) currentDiff = DifficultyManager.Instance.currentDifficulty;

        switch (currentDiff)
        {
            case DifficultyLevel.Easy:
                minAggressionCap = 0.2f;
                maxAggressionCap = 0.45f;
                difficultyMultiplier = 0.6f;
                break;
            case DifficultyLevel.Normal:
                minAggressionCap = 0.35f;
                maxAggressionCap = 0.7f;
                difficultyMultiplier = 1.0f;
                break;
            case DifficultyLevel.Hard:
                minAggressionCap = 0.55f;
                maxAggressionCap = 0.85f;
                difficultyMultiplier = 1.3f;
                break;
            case DifficultyLevel.Chaos:
                minAggressionCap = 0.75f;
                maxAggressionCap = 0.95f;
                difficultyMultiplier = 1.6f;
                break;
        }

        float factionMorale = (unitTeam == MusouUnit.Team.PlayerSide) ? playerFactionMorale : enemyFactionMorale;

        // Allow 0 morale to actually penalize aggression instead of resetting to 50!
        float normalizedMoraleCurve = (factionMorale - 50f) / 50f;
        float moraleInfluenceValue = normalizedMoraleCurve * 0.25f;

        // Lower minimum cap when morale is broken (< 25) so demoralized squads hesitate
        float effectiveMinCap = (factionMorale < 25f) ? 0.10f : minAggressionCap;

        float finalCalculatedScore = (activeBaseAggression * difficultyMultiplier) + moraleInfluenceValue;
        return Mathf.Clamp(finalCalculatedScore, effectiveMinCap, maxAggressionCap);

    }

    public void ApplyScriptedMoraleCrisis(MusouUnit.Team targetedTeam, float moraleLossAmount)
    {
        // If no custom loss parameter was explicitly passed, pull directly from your Inspector slider!
        if (moraleLossAmount < 0f)
        {
            moraleLossAmount = EventMoraleLoss;
        }

        float absoluteLossValue = Mathf.Abs(moraleLossAmount);

        if (BattlefieldManager.Instance != null)
        {
            var targetFactionList = (targetedTeam == MusouUnit.Team.EnemySide) ?
                                     BattlefieldManager.Instance.enemySideUnits :
                                     BattlefieldManager.Instance.playerSideUnits;

            if (targetFactionList != null)
            {
                for (int u = 0; u < targetFactionList.Count; u++)
                {
                    MusouUnit soldier = targetFactionList[u];
                    if (soldier != null)
                    {
                        soldier.stats.morale = (int)Mathf.Clamp(soldier.stats.morale - absoluteLossValue, 0f, 100f);

                    }
                }
            }
        }

        if (targetedTeam == MusouUnit.Team.PlayerSide)
        {
            ChangeMorale(MusouUnit.Team.EnemySide, absoluteLossValue);
        }
        else if (targetedTeam == MusouUnit.Team.EnemySide)
        {
            // Symmetrically boost the Player side if the fire attack hits the enemy lines instead.
            ChangeMorale(MusouUnit.Team.PlayerSide, absoluteLossValue);
        }
    }
}