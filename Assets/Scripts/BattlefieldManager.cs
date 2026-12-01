using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BattlefieldManager : MonoBehaviour
{
    public static BattlefieldManager Instance;

    public List<MusouUnit> playerSideUnits = new List<MusouUnit>();
    public List<MusouUnit> enemySideUnits = new List<MusouUnit>();

    [Header("Off-Screen Simulation Settings")]
    public float simulationTickRate = 1.0f;
    public float offScreenDistanceThreshold = 20f;
    [Range(1, 20)] public int maxHitsPerSidePerTick = 6;


    [Header("⚖️ Off-Screen Casualty Tuning")]
    [Tooltip("Multiplies off-screen damage dealt BY enemies TO allies (e.g., 1.8 = allies take 80% more damage).")]
    [Range(0.5f, 10.0f)] public float enemyOffScreenDamageMultiplier = 1.8f;

    [Tooltip("Multiplies off-screen damage dealt BY allies TO enemies (e.g., 0.8 = enemies survive slightly longer).")]
    [Range(0.5f, 10.0f)] public float allyOffScreenDamageMultiplier = 0.85f;


    private Transform playerTransform;

    public float offScreenScale = 0.25f;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) playerTransform = playerObj.transform;

        DebugCheckStageCommanders();
        StartCoroutine(BackgroundCombatSimulationRoutine());
    }
    public List<MusouUnit> activeUnits
    {
        get
        {
            List<MusouUnit> combinedList = new List<MusouUnit>(playerSideUnits);
            combinedList.AddRange(enemySideUnits);
            return combinedList;
        }
    }

    public void RegisterUnit(MusouUnit unit)
    {
        if (unit == null) return;

        // Prevent dying or pooled units with 0 HP from re-registering!
        Health h = unit.GetComponent<Health>() ?? unit.GetComponentInChildren<Health>();
        if (h != null && h.currentHealth <= 0) return;

        if (unit.unitTeam == MusouUnit.Team.PlayerSide && !playerSideUnits.Contains(unit))
        {
            playerSideUnits.Add(unit);
            Debug.Log($"<color=cyan>[ALLY REGISTERED]:</color> {unit.name} added! Total Allies: {playerSideUnits.Count}\n{System.Environment.StackTrace}");
        }
        else if (unit.unitTeam == MusouUnit.Team.EnemySide && !enemySideUnits.Contains(unit))
        {
            enemySideUnits.Add(unit);
        }
    }


    public void UnregisterUnit(MusouUnit unit)
    {
        if (playerSideUnits.Contains(unit)) playerSideUnits.Remove(unit);
        if (enemySideUnits.Contains(unit)) enemySideUnits.Remove(unit);
    }

    public Transform RequestClosestGlobalEnemy(Vector2 queryingUnitPos, MusouUnit.Team queryingTeam)
    {
        List<MusouUnit> opposingList = (queryingTeam == MusouUnit.Team.PlayerSide) ? enemySideUnits : playerSideUnits;
        opposingList.RemoveAll(u => u == null);

        if (opposingList.Count == 0) return null;

        Transform closestTarget = null;
        float closestSqrDistance = float.MaxValue;

        for (int i = 0; i < opposingList.Count; i++)
        {
            MusouUnit candidate = opposingList[i];
            if (candidate == null) continue;

            Health h = candidate.GetComponent<Health>() ?? candidate.GetComponentInChildren<Health>();
            if (h != null && h.currentHealth <= 0) continue;

            Vector2 candidatePos = (candidate.rb != null) ? candidate.rb.position : (Vector2)candidate.transform.position;
            float sqrDist = (candidatePos - queryingUnitPos).sqrMagnitude;

            if (sqrDist < closestSqrDistance)
            {
                closestSqrDistance = sqrDist;
                closestTarget = candidate.transform;
            }
        }

        return closestTarget;
    }

    private float momentumShiftTimer = 0f;
    private float currentMomentumBias = 0f; // Negative = Enemy push, Positive = Ally push

    private IEnumerator BackgroundCombatSimulationRoutine()
    {
        float offScreenSqrThreshold = offScreenDistanceThreshold * offScreenDistanceThreshold;
        float skirmishRadius = 6.0f;
        float skirmishSqrRadius = skirmishRadius * skirmishRadius;

        while (true)
        {
            yield return new WaitForSeconds(simulationTickRate);

            playerSideUnits.RemoveAll(u => u == null);
            enemySideUnits.RemoveAll(u => u == null);

            if (playerTransform == null)
            {
                GameObject pObj = GameObject.FindGameObjectWithTag("Player");
                if (pObj != null) playerTransform = pObj.transform;
                continue;
            }

            momentumShiftTimer += simulationTickRate;
            currentMomentumBias = Mathf.Sin(momentumShiftTimer * 0.45f) * 0.15f;

            Vector2 playerPos = playerTransform.position;

            int enemyHitsLanded = 0;
            int allyHitsLanded = 0;

            // Front-line engagement cap: max 2 attackers can reach a single defender per tick
            Dictionary<MusouUnit, int> attackersPerDefender = new Dictionary<MusouUnit, int>();
            int maxAttackersPerDefender = 2;

            // ========================================================================
            // 🟩 LOOP PASS A: ENEMY ATTACK SQUAD TRACE
            // ========================================================================
            int enemyCount = enemySideUnits.Count;
            if (enemyCount > 0)
            {
                int startOffset = Random.Range(0, enemyCount);
                for (int i = 0; i < enemyCount; i++)
                {
                    if (enemyHitsLanded >= maxHitsPerSidePerTick) break;

                    MusouUnit enemyUnit = enemySideUnits[(i + startOffset) % enemyCount];
                    if (enemyUnit == null) continue;

                    Vector2 enemyPos = enemyUnit.transform.position;
                    if ((enemyPos - playerPos).sqrMagnitude < offScreenSqrThreshold) continue;

                    MusouUnit nearbyAlly = FindRandomNearbyOpponent(enemyPos, playerSideUnits, skirmishSqrRadius);
                    if (nearbyAlly == null) continue;

                    attackersPerDefender.TryGetValue(nearbyAlly, out int engagedCount);
                    if (engagedCount >= maxAttackersPerDefender) continue;
                    attackersPerDefender[nearbyAlly] = engagedCount + 1;

                    float moraleBonus = ((enemyUnit.stats.morale - 50f) / 100f) * 0.15f;
                    float enemyHitChance = Mathf.Clamp(0.22f + moraleBonus - currentMomentumBias, 0.08f, 0.45f);
                    if (Random.value > enemyHitChance) continue;

                    ExecuteSimulatedAttack(enemyUnit, nearbyAlly);
                    enemyHitsLanded++;
                }
            }

            // ========================================================================
            // 🟩 LOOP PASS B: ALLY ATTACK SQUAD TRACE
            // ========================================================================
            int allyCount = playerSideUnits.Count;
            if (allyCount > 0)
            {
                int startOffset = Random.Range(0, allyCount);
                for (int j = 0; j < allyCount; j++)
                {
                    if (allyHitsLanded >= maxHitsPerSidePerTick) break;

                    MusouUnit alliedUnit = playerSideUnits[(j + startOffset) % allyCount];
                    if (alliedUnit == null) continue;

                    Vector2 allyPos = alliedUnit.transform.position;
                    if ((allyPos - playerPos).sqrMagnitude < offScreenSqrThreshold) continue;

                    MusouUnit nearbyEnemy = FindRandomNearbyOpponent(allyPos, enemySideUnits, skirmishSqrRadius);
                    if (nearbyEnemy == null) continue;

                    attackersPerDefender.TryGetValue(nearbyEnemy, out int engagedCount);
                    if (engagedCount >= maxAttackersPerDefender) continue;
                    attackersPerDefender[nearbyEnemy] = engagedCount + 1;

                    float moraleBonus = ((alliedUnit.stats.morale - 50f) / 100f) * 0.15f;
                    float allyHitChance = Mathf.Clamp(0.22f + moraleBonus + currentMomentumBias, 0.08f, 0.45f);
                    if (Random.value > allyHitChance) continue;

                    ExecuteSimulatedAttack(alliedUnit, nearbyEnemy);
                    allyHitsLanded++;
                }
            }
        }
    }



    private MusouUnit FindRandomNearbyOpponent(Vector2 attackerPos, List<MusouUnit> opposingList, float maxSqrRadius)
    {
        MusouUnit chosenTarget = null;
        int candidatesFound = 0;

        for (int i = 0; i < opposingList.Count; i++)
        {
            MusouUnit candidate = opposingList[i];
            if (candidate == null) continue;

            if (((Vector2)candidate.transform.position - attackerPos).sqrMagnitude <= maxSqrRadius)
            {
                candidatesFound++;
                // Reservoir sampling: picks a random enemy within melee clash range so damage spreads naturally across the front line!
                if (Random.Range(0, candidatesFound) == 0)
                {
                    chosenTarget = candidate;
                }
            }
        }

        return chosenTarget;
    }



    private void ExecuteSimulatedAttack(MusouUnit attacker, MusouUnit defender)
    {
        if (attacker == null || defender == null) return;

        Health defenderHealth = defender.GetComponent<Health>() ?? defender.GetComponentInChildren<Health>();
        if (defenderHealth == null || defenderHealth.currentHealth <= 0) return;

        // Trigger minimap combat pulse for both attacker and defender
        Health attackerHealth = attacker.GetComponent<Health>() ?? attacker.GetComponentInChildren<Health>();
        if (attackerHealth != null) attackerHealth.ForceMinimapFlash();
        defenderHealth.ForceMinimapFlash();

        // 1. Base Attack, Defense, and Morale Mitigation
        float rawAttack = attacker.stats.attackPower > 0 ? attacker.stats.attackPower : 5f;
        float baseDefense = defender.stats.defensePower;

        float attackerMoraleMultiplier = 1.0f + ((attacker.stats.morale - 50f) / 100f);
        float defenderMoraleMultiplier = 1.0f + ((defender.stats.morale - 50f) / 100f);

        float calculatedAttack = rawAttack * attackerMoraleMultiplier;
        float effectiveDefense = baseDefense * defenderMoraleMultiplier;

        float baseCombatMitigation = calculatedAttack - (effectiveDefense * 0.5f);
        float absoluteMinimumPenetrationFloor = calculatedAttack * 0.25f;
        float rawCalculatedDamage = Mathf.Max(baseCombatMitigation, absoluteMinimumPenetrationFloor);

        // 2. Apply Casualty Sliders, Random Strike Variance (±35%), and Officer Bonus
        float factionDamageScale = (attacker.unitTeam == MusouUnit.Team.EnemySide)
            ? enemyOffScreenDamageMultiplier
            : allyOffScreenDamageMultiplier;

        float randomStrikeVariance = Random.Range(0.65f, 1.35f);
        float officerBonus = attacker.isOfficer ? 1.5f : 1.0f;
        float offScreenScale = 0.22f;

        float scaledDamage = rawCalculatedDamage * offScreenScale * factionDamageScale * randomStrikeVariance * officerBonus;

        // Probabilistic rounding for smooth sub-integer damage handling
        int finalStepDamage = Mathf.FloorToInt(scaledDamage);
        float remainder = scaledDamage - finalStepDamage;
        if (Random.value < remainder)
        {
            finalStepDamage += 1;
        }

        if (finalStepDamage <= 0) return;

        // 3. Officer "Last Stand" Rescue Buffer:
        // Slows damage to 2 HP max per hit when an allied officer drops below 25% HP so you have time to rescue them
        if (defender.isOfficer && defender.unitTeam == MusouUnit.Team.PlayerSide)
        {
            float healthPct = (float)defenderHealth.currentHealth / Mathf.Max(1, defenderHealth.maxHealth);
            if (healthPct <= 0.25f)
            {
                finalStepDamage = Mathf.Min(finalStepDamage, 2);
            }
        }

        // 4. Apply Damage & Update Health Bar
        defenderHealth.currentHealth -= finalStepDamage;

        if (defenderHealth.healthBar != null)
        {
            defenderHealth.healthBar.UpdateBar(defenderHealth.currentHealth, defenderHealth.maxHealth);
        }

        // 5. Handle Death, Immediate Unregistration, and Morale Shift
        if (defenderHealth.currentHealth <= 0)
        {
            defenderHealth.currentHealth = 0;
            UnregisterUnit(defender);

            if (MoraleManager.Instance != null)
            {
                float offScreenPointsGranted = defender.isOfficer ? 8f : 0.10f;
                MusouUnit.Team victoriousFactionTeam = (defender.unitTeam == MusouUnit.Team.EnemySide)
                    ? MusouUnit.Team.PlayerSide
                    : MusouUnit.Team.EnemySide;

                MoraleManager.Instance.ChangeMorale(victoriousFactionTeam, offScreenPointsGranted);
            }

            defenderHealth.Die();
        }
    }

   

    [ContextMenu("Debug: Show Stage Commanders")]
    public void DebugCheckStageCommanders()
    {
        MusouUnit[] allUnits = FindObjectsByType<MusouUnit>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int foundCount = 0;

        for (int i = 0; i < allUnits.Length; i++)
        {
            MusouUnit unit = allUnits[i];
            if (unit != null && unit.isStageCommander)
            {
                foundCount++;
                string activeStatus = unit.gameObject.activeInHierarchy ? "ACTIVE" : "DISABLED";
                Debug.Log($"<color=cyan>[STAGE COMMANDER #{foundCount}]:</color> <b>{unit.gameObject.name}</b> | Team: {unit.unitTeam} | Status: {activeStatus} | Position: {unit.transform.position}", unit.gameObject);
            }
        }

        if (foundCount == 0)
        {
            Debug.LogWarning("<color=yellow>[STAGE COMMANDERS]:</color> None found! No unit in this scene has 'isStageCommander' checked.");
        }
    }



}