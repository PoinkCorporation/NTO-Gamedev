using System.Collections.Generic;
using Ink.Runtime;

public interface IDialogueVariables
{
    IReadOnlyDictionary<string, Ink.Runtime.Object> Variables { get; }
    void SetVariable(string name, object value);
    void StartListening(Story story);
    void StopListening(Story story);
}