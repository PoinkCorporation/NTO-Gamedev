using System;
using System.Collections.Generic;
using Ink.Runtime;

public sealed class DialogueRunner {
    public event Action<string, DialogueTags> LineStarted;
    public event Action<IReadOnlyList<string>> ChoicesShown;
    public event Action Ended;

    Story story;
    readonly IDialogueVariables variables;
    bool IsRunning => story != null;

    public DialogueRunner(IDialogueVariables variables)
    {
        this.variables = variables;
    }
    
    public void Enter(string inkJson)
    {
        if (IsRunning) return;

        story = new Story(inkJson);

        variables.StartListening(story);

        Advance();
    }
    public void TryContinue()
    {
        if (story == null) return;
        if (story.currentChoices.Count > 0) return;
        Advance();
    }
    public void Choose(int index)
    {
        if (story == null || index < 0 || index >= story.currentChoices.Count) return;

        story.ChooseChoiceIndex(index);
        Advance();
    }
    public Ink.Runtime.Object GetVariable(string name)
    {
        variables.Variables.TryGetValue(name, out Ink.Runtime.Object value);
        return value;
    }

    void Advance()
    {
        if (story == null) return;

        if (story.canContinue)
        {
            string line = story.Continue();
            DialogueTags tags = DialogueTags.Parse(story.currentTags);
            LineStarted?.Invoke(line, tags);

            if (story.currentChoices.Count > 0)
                ChoicesShown?.Invoke(GetChoiceTexts());
            return;
        }

        if (story.currentChoices.Count > 0)
        {
            ChoicesShown?.Invoke(GetChoiceTexts());
            return;
        }

        Exit();
    }
    void Exit()
    {
        if (story != null) variables.StopListening(story);
        story = null;
        Ended?.Invoke(); 
    }

    IReadOnlyList<string> GetChoiceTexts()
    {
        var texts = new List<string>(story.currentChoices.Count);
        foreach (Choice choice in story.currentChoices) 
            texts.Add(choice.text);
        
        return texts;
    }
}