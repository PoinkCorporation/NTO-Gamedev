using System;
using System.Collections.Generic;

public interface IDialogueView
{
    event Action TypingCompleted;
    event Action<int, char> CharacterTyped;
    event Action<int> ChoiceSelected;

    void Show();
    void Hide();
    void Reset();

    void SetSpeaker(string name);
    void ShowLine(string line);
    void SkipTyping();

    void ShowChoices(IReadOnlyList<string> choices); 
    void HideChoices();
}