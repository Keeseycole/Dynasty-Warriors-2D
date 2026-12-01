using UnityEngine;
using UnityEngine.Events;

public class CommanderEscapeTrigger : MonoBehaviour
{
    public enum EscapeOutcome
    {
        Victory,
        Defeat
    }

    [Header("🏁 Outcome When Commander Escapes")]
    [Tooltip("Choose Victory (allied commander escapes) or Defeat (enemy commander escapes).")]
    public EscapeOutcome outcomeOnEscape = EscapeOutcome.Defeat;

    [Header("🎯 Who Triggers This Escape Zone?")]
    [Tooltip("Option A: Drag a specific commander GameObject here (e.g., Dong Zhuo or Liu Bei). Leave empty to detect any Stage Commander on the target team.")]
    public GameObject specificCommanderObject;

    [Tooltip("Option B: Used if Specific Commander Object is empty — triggers when any Stage Commander on this team enters.")]
    public MusouUnit.Team targetCommanderTeam = MusouUnit.Team.EnemySide;

    [Header("👻 Escape Cleanup & Dialogue")]
    [Tooltip("Hide the commander GameObject as soon as they step through the escape point.")]
    public bool hideCommanderOnEscape = true;
    public DialogConversation escapeConversation;
    public MusouConversationNode escapeConversationNode;

    [Header("⚡ Extra Events")]
    public UnityEvent onCommanderEscapedEvent;

    private bool hasTriggered = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasTriggered) return;

        MusouUnit enteringUnit = other.GetComponent<MusouUnit>() ?? other.GetComponentInParent<MusouUnit>();
        if (enteringUnit == null) return;

        // Ignore dead or dying units
        Health unitHealth = enteringUnit.GetComponent<Health>() ?? enteringUnit.GetComponentInChildren<Health>();
        if (unitHealth != null && unitHealth.currentHealth <= 0) return;

        bool isMatchingCommander = false;

        if (specificCommanderObject != null)
        {
            if (enteringUnit.gameObject == specificCommanderObject || other.transform.root.gameObject == specificCommanderObject)
            {
                isMatchingCommander = true;
            }
        }
        else if (enteringUnit.isStageCommander && enteringUnit.unitTeam == targetCommanderTeam)
        {
            isMatchingCommander = true;
        }

        if (!isMatchingCommander) return;

        hasTriggered = true;

        // 1. Play escape dialogue through your MusouDialogManager
        if (MusouDialogManager.Instance != null)
        {
            if (escapeConversation != null)
            {
                MusouDialogManager.Instance.PlayConversation(escapeConversation);
            }
            else if (escapeConversationNode != null)
            {
                MusouDialogManager.Instance.StartActiveNodeConversation(escapeConversationNode);
            }
        }

        // 2. Hide the escaped commander so they vanish off the map
        if (hideCommanderOnEscape)
        {
            enteringUnit.gameObject.SetActive(false);
        }

        // 3. Fire any custom Inspector events
        onCommanderEscapedEvent?.Invoke();

        // 4. Trigger your BattleEndManager cinematic sequence
        if (BattleEndManager.Instance != null)
        {
            if (outcomeOnEscape == EscapeOutcome.Victory)
            {
                BattleEndManager.Instance.TriggerVictoryFromEscape();
            }
            else
            {
                BattleEndManager.Instance.TriggerDefeatFromEscape();
            }
        }
        else
        {
            Debug.LogWarning("[ESCAPE TRIGGER]: BattleEndManager.Instance is missing in the scene!");
        }
    }
}

