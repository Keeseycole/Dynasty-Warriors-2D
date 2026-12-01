using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class OfficerDefeatGateOpener : MonoBehaviour
{
    [Header("🚪 Gates & Objects to Open / Destroy")]
    [Tooltip("Drag any gate, barricade, or obstacle GameObjects here to destroy or disable them when this officer falls.")]
    public List<GameObject> objectsToOpenOrDestroy = new List<GameObject>();

    [Tooltip("If checked, permanently destroys the objects. If unchecked, disables them via SetActive(false).")]
    public bool destroyObjectsInsteadOfDisable = true;

    [Header("⏱️ Delay & Audio Settings")]
    [Tooltip("Optional delay (in seconds) after the officer dies before the gate opens.")]
    public float delayBeforeOpening = 1.0f;

    [Tooltip("Optional SFX name from SoundManager to play when the gate opens (e.g., 'GateOpen' or 'Explosion').")]
    public string gateOpenSFXName;

 
    [Header("⚡ Extra Events")]
    public UnityEvent onGateOpenedEvent;

    private bool hasTriggered = false;

    public void TriggerGateOnDefeat()
    {
        if (hasTriggered) return;
        hasTriggered = true;

        // Host the delay coroutine on a persistent manager so Destroy(gameObject) on the dying officer doesn't cancel it
        MonoBehaviour host = (BattlefieldManager.Instance != null)
            ? (MonoBehaviour)BattlefieldManager.Instance
            : (BattleEndManager.Instance != null ? (MonoBehaviour)BattleEndManager.Instance : MusouDialogManager.Instance);

        if (host != null && delayBeforeOpening > 0f)
        {
            host.StartCoroutine(OpenGateAfterDelayRoutine());
        }
        else
        {
            ExecuteGateOpening();
        }
    }

    private IEnumerator OpenGateAfterDelayRoutine()
    {
        yield return new WaitForSeconds(delayBeforeOpening);
        ExecuteGateOpening();
    }

    private void ExecuteGateOpening()
    {
        // 1. Open / Destroy all assigned gates or obstacles
        for (int i = 0; i < objectsToOpenOrDestroy.Count; i++)
        {
            GameObject targetObj = objectsToOpenOrDestroy[i];
            if (targetObj == null) continue;

            if (destroyObjectsInsteadOfDisable)
            {
                Destroy(targetObj);
            }
            else
            {
                targetObj.SetActive(false);
            }
        }

        // 2. Play gate-opening sound effect if configured
        if (!string.IsNullOrEmpty(gateOpenSFXName) && SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX(gateOpenSFXName, 1f);
        }

        // 4. Trigger any extra Inspector events (such as enabling allied advance waypoints)
        onGateOpenedEvent?.Invoke();
    }
}
