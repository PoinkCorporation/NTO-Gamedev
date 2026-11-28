using System.Xml.Serialization;
using Ink.UnityIntegration;
using Unity.VisualScripting;
using UnityEngine;

public class DialogueTrigger : MonoBehaviour
{
    [SerializeField] DialogueManager manager;
    [SerializeField] InkFile inkFile;

    public void StartDialogue()
    {
        manager.EnterDialogueMode(inkFile);
    }
}
