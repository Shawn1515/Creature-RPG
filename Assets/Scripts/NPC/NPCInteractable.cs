using UnityEngine;
using UnityEngine.Events;

public class NPCInteractable : MonoBehaviour, IInteractable
{
    [TextArea]
    public string[] dialogueLines;
    public string NPCName;
    [Tooltip("Unique, stable ID used to persist this NPC's one-time interaction.")]
    public string interactionId;

    [TextArea]
    public string[] repeatDialogue;

    public UnityEvent action;

    private bool didAction = false;
    public bool HasOneTimeAction =>
        action != null && action.GetPersistentEventCount() > 0;

    public void Interact()
    {
        FacePlayer();

        if (SaveManager.Instance != null)
            didAction =
                SaveManager.Instance.HasCompletedNPCInteraction(interactionId);

        if (!didAction && HasOneTimeAction)
        {
            DialogueUI.Instance.SetOnFinished(() =>
            {
                action.Invoke();
                didAction = true;

                if (SaveManager.Instance != null)
                    SaveManager.Instance.MarkNPCInteractionCompleted(interactionId);
            });
            DialogueUI.Instance.StartDialogue(dialogueLines, NPCName, false);
        }
        else
        {
            if (repeatDialogue != null && repeatDialogue.Length != 0)
            {
                DialogueUI.Instance.StartDialogue(repeatDialogue, NPCName, false);
            }
            else
            {
                DialogueUI.Instance.StartDialogue(dialogueLines, NPCName, false);
            }
        }
    }

    private void OnValidate()
    {
        if (HasOneTimeAction && string.IsNullOrWhiteSpace(interactionId))
        {
            Debug.LogWarning(
                name + ": Assign a unique interaction ID for this one-time interaction.",
                this
            );
        }
    }

    private void FacePlayer()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) {
            return;
        }

        Vector3 direction = player.transform.position - transform.position;
        direction.y = 0f;
        transform.rotation = Quaternion.LookRotation(direction);
    }
}