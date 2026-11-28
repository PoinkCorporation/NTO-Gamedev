using System;
using System.Collections.Generic;
using Ink.UnityIntegration;
using UnityEngine;

public sealed class DialogueManager : MonoBehaviour
{
    public event Action<string> FaceChanged;

    [Header("Load globals JSON")]
    [SerializeField] InkFile globalsInk;

    [Header("Adapters")]
    [SerializeField] DialogueView viewComponent;
    [SerializeField] DialogueAudioPlayer audioPlayer;

    IDialogueView View => viewComponent;

    public event Action OnShowDialogue;
    public event Action OnCloseDialogue;

    public bool IsRunning => state != DialogueState.Idle;

    DialogueRunner runner;
    DialogueVariables variables;

    Action onDialogueFinished;

    DialogueState state = DialogueState.Idle;
    IReadOnlyList<string> pendingChoices;

    string currentLineFace;

    void Awake()
    {
        variables = new DialogueVariables(globalsInk);
        runner = new DialogueRunner(variables);

        runner.LineStarted += OnLineStarted;
        runner.ChoicesShown += OnChoicesShown;
        runner.Ended += OnEnded;

        View.TypingCompleted += OnTypingCompleted;
        View.ChoiceSelected += OnChoiceSelected;
        View.CharacterTyped += audioPlayer.OnCharacterTyped;
    }

    public void SetVariable(string name, object value)
    {
        if (variables != null)
            variables.SetVariable(name, value);
    }

    public void EnterDialogueMode(InkFile inkFile, Action onFinished = null)
    {
        if (state != DialogueState.Idle) return;

        onDialogueFinished = onFinished;
        pendingChoices = null;
        currentLineFace = null;

        View.Reset();
        View.Show();
        OnShowDialogue?.Invoke();
        FaceChanged?.Invoke("silent");

        runner.Enter(inkFile.storyJson);
    }

    public void OnChoiceSelected(int index)
    {
        if (state != DialogueState.WaitingForChoice) return;

        View.HideChoices();
        runner.Choose(index);
    }

    void Update()
    {
        if (!InputManager.ContinueDialogueWasPressed) return;

        if (state == DialogueState.ShowingLine)
        {
            View.SkipTyping();
            audioPlayer.Stop();
        }
        else if (state == DialogueState.WaitingForInput)
            runner.TryContinue();
    }

    void OnLineStarted(string line, DialogueTags tags)
    {
        state = DialogueState.ShowingLine;

        currentLineFace = tags.Face;
        string face = string.IsNullOrEmpty(tags.Face) ? "talking" : tags.Face;

        FaceChanged?.Invoke(face);

        if (tags.Speaker != null) View.SetSpeaker(tags.Speaker);
        if (tags.Audio != null) audioPlayer.SetAudioInfo(tags.Audio);

        View.ShowLine(line);
    }

    void OnChoicesShown(IReadOnlyList<string> choices)
    {
        if (state == DialogueState.ShowingLine)
        {
            pendingChoices = choices;
            return;
        }

        state = DialogueState.WaitingForChoice;
        View.ShowChoices(choices);
    }

    void OnTypingCompleted()
    {
        if (pendingChoices != null)
        {
            state = DialogueState.WaitingForChoice;
            View.ShowChoices(pendingChoices);
            pendingChoices = null;
        }
        else
        {
            state = DialogueState.WaitingForInput;
        }

        bool autoTalking = string.IsNullOrEmpty(currentLineFace) || currentLineFace == "talking";
        
        if (autoTalking) FaceChanged?.Invoke("silent");
    }

    void OnEnded()
    {
        state = DialogueState.Idle;
        View.Hide();
        OnCloseDialogue?.Invoke();

        Action callback = onDialogueFinished;
        onDialogueFinished = null;
        currentLineFace = null;

        if (callback == null)
            FaceChanged?.Invoke("silent");
        
        callback?.Invoke();
    }

    void OnApplicationQuit()
    {
        variables.SaveVariables();
    }
}