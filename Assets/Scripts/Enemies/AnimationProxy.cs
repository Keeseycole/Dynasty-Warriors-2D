using UnityEngine;

public class AnimationProxy : MonoBehaviour
{
    private MusouUnit parentUnit;
    private PlayerController parentPlayer;

    // Direct structural links cached out safely
    private PlayerCombo parentCombo;

    void Awake()
    {
        // 🟢 DYNAMIC PARENT ROOT CACHING:
        // Cache your primary scripts using absolute root searches to prevent frame separation errors!
        parentUnit = GetComponentInParent<MusouUnit>();
        parentCombo = GetComponentInParent<PlayerCombo>();

        if (parentUnit == null)
        {
            parentPlayer = GetComponentInParent<PlayerController>();
        }
    }

    public void UnlockComboWindow()
    {
        if (parentCombo != null) parentCombo.UnlockComboWindow();
        else GetComponentInParent<PlayerCombo>()?.UnlockComboWindow();
    }

    public void ClearComboLockOnAnimationEnd()
    {
        if (parentCombo != null) parentCombo.ClearComboLockOnAnimationEnd();
        else GetComponentInParent<PlayerCombo>()?.ClearComboLockOnAnimationEnd();
    }

    public void ApplyDamageToTarget()
    {
        // 🟢 RUNTIME COUPLING SAFE GUARD:
        // If high-velocity frame overlaps wiped out the cached reference, force a quick re-scan
        if (parentUnit == null && parentPlayer == null)
        {
            parentUnit = GetComponentInParent<MusouUnit>();
            if (parentUnit == null) parentPlayer = GetComponentInParent<PlayerController>();
        }

        if (parentUnit != null)
        {
            // Verify the unit is alive and not currently locked up internally before sending damage passes
            if (parentUnit.currentState != EnemyState.Death)
            {
                parentUnit.ApplyDamageToTarget();
            }
        }
        else if (parentPlayer != null)
        {
            parentPlayer.ApplyDamageToTarget();
        }
        else
        {
            Debug.LogWarning($"AnimationProxy on {gameObject.name} has no valid Player or AI parent script component attached!");
        }
    }

    public void TriggerFootstepFromAnimationEvent()
    {
        if (SoundManager.Instance == null) return;

        Vector2 checkOrigin = (Vector2)transform.position + new Vector2(0f, -0.2f);
        float sensorRadius = 0.2f;

        Collider2D hitFloor = Physics2D.OverlapCircle(checkOrigin, sensorRadius);
        string activeSurfaceTag = "Dirt";

        if (hitFloor != null)
        {
            activeSurfaceTag = hitFloor.gameObject.tag;
        }

        SoundManager.Instance.PlayFootstepSFX(activeSurfaceTag);
    }
}