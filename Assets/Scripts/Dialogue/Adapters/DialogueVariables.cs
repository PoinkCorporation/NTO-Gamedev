using System;
using UnityEngine;
using Ink.Runtime;
using System.Collections.Generic;
using Ink.UnityIntegration;

public class DialogueVariables : IDialogueVariables
{
    public IReadOnlyDictionary<string, Ink.Runtime.Object> Variables => variables;

    readonly Dictionary<string, Ink.Runtime.Object> variables = new Dictionary<string, Ink.Runtime.Object>();
    Story globalVariablesStory;
    Story activeStory;
    const string saveVariablesKey = "INK_VARIABLES";

    public DialogueVariables(InkFile globalsInk)
    {
        if (globalsInk == null)
            throw new InvalidOperationException("DialogueVariables requires a globals InkFile.");

        if (!globalsInk.isCompiled)
            throw new InvalidOperationException($"Globals InkFile '{globalsInk.name}' is not compiled. Enable 'Compile As Master File' for it.");

        globalVariablesStory = new Story(globalsInk.storyJson);
        // if we have saved data, Load it
        if (PlayerPrefs.HasKey(saveVariablesKey))
        {
            string jsonState = PlayerPrefs.GetString(saveVariablesKey);
            globalVariablesStory.state.LoadJson(jsonState);
        }

        foreach (string name in globalVariablesStory.variablesState)
        {
            Ink.Runtime.Object value = globalVariablesStory.variablesState.GetVariableWithName(name);
            variables[name] = value;
        }
    }

    public static void ClearSavedVariables()
    {
        PlayerPrefs.DeleteKey(saveVariablesKey);
        PlayerPrefs.Save();
    }

    public void SaveVariables()
    {
        if (globalVariablesStory != null) 
        {
            VariablesToStory(globalVariablesStory);
            PlayerPrefs.SetString(saveVariablesKey, globalVariablesStory.state.ToJson());
        }
    }

    public void SetVariable(string name, object value)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Variable name is required.", nameof(name));

        Ink.Runtime.Object converted = value as Ink.Runtime.Object ?? Ink.Runtime.Value.Create(value);
        variables[name] = converted;

        Story target = activeStory ?? globalVariablesStory;
        if (target != null)
            target.variablesState.SetGlobal(name, converted);
    }

    public void StartListening(Story story)
    {
        activeStory = story;
        VariablesToStory(story);
        story.variablesState.variableChangedEvent += VariableChanged;
    }

    public void StopListening(Story story)
    {
        story.variablesState.variableChangedEvent -= VariableChanged;
        if (ReferenceEquals(activeStory, story))
            activeStory = null;
    }

    void VariableChanged(string name, Ink.Runtime.Object value)
    {
        if (variables.ContainsKey(name))
        {
            variables[name] = value;
        }
    }

    void VariablesToStory(Story story)
    {
        foreach (KeyValuePair<string, Ink.Runtime.Object> variable in variables)
        {
            story.variablesState.SetGlobal(variable.Key, variable.Value);
        }
    }
}
