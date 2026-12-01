using System.Collections;
using UnityEngine;

public class OfficerDefeatTriggerSpawner : MonoBehaviour
{
    [Header("⏱️ Delay Before Trigger Appears")]
    [Tooltip("How many seconds after this officer is defeated before the DialogZoneTrigger turns on.")]
    public float delaySeconds = 3.0f;

    [Header("🎯 DialogZoneTrigger to Enable")]
    [Tooltip("Drag your disabled DialogZoneTrigger GameObject from the Hierarchy here.")]
    public GameObject dialogZoneTriggerObject;

    [Header("📍 Optional Repositioning")]
    [Tooltip("Check this if you want the DialogZoneTrigger to move to the spot where this officer died.")]
    public bool moveTriggerToDeathLocation = false;

    private bool hasTriggered = false;

    public void TriggerOnOfficerDefeat()
    {
        if (hasTriggered) return;
        hasTriggered = true;

        Vector3 deathPosition = transform.position;

        // Run the coroutine on a persistent manager so the dying officer being destroyed doesn't stop the timer!
        MonoBehaviour host = (BattlefieldManager.Instance != null)
            ? (MonoBehaviour)BattlefieldManager.Instance
            : MusouDialogManager.Instance;

        if (host != null)
        {
            host.StartCoroutine(ActivateZoneAfterDelay(deathPosition));
        }
        else if (dialogZoneTriggerObject != null)
        {
            if (moveTriggerToDeathLocation) dialogZoneTriggerObject.transform.position = deathPosition;
            dialogZoneTriggerObject.SetActive(true);
        }
    }

    private IEnumerator ActivateZoneAfterDelay(Vector3 deathPosition)
    {
        if (delaySeconds > 0f)
        {
            yield return new WaitForSeconds(delaySeconds);
        }

        if (dialogZoneTriggerObject != null)
        {
            if (moveTriggerToDeathLocation)
            {
                dialogZoneTriggerObject.transform.position = deathPosition;
            }

            dialogZoneTriggerObject.SetActive(true);
        }
    }
}

