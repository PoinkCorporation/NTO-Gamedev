using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class DialogueView : MonoBehaviour, IDialogueView
{
    public event Action TypingCompleted;
    public event Action<int, char> CharacterTyped;
    public event Action<int> ChoiceSelected;
    
    [Header("Dialogue UI")]
    [SerializeField] GameObject dialoguePanel;
    [SerializeField] TextMeshProUGUI displayNameText;
    // [SerializeField] Animator portraitAnimator;
    [SerializeField] TypeWriterEffect typewriter;

    [Header("Choices UI")]
    [SerializeField] GameObject[] choicesUI;

    TextMeshProUGUI[] choiceTexts;

    void Awake()
    {
        choiceTexts = new TextMeshProUGUI[choicesUI.Length];
        for (int i = 0; i < choicesUI.Length; i++)
        {
            choiceTexts[i] = choicesUI[i].GetComponentInChildren<TextMeshProUGUI>();

            int index = i;
            choicesUI[i].GetComponent<Button>().onClick.AddListener(() => ChoiceSelected?.Invoke(index));
        }

        typewriter.Completed += () => TypingCompleted?.Invoke();
        typewriter.CharacterTyped += (i, c) => CharacterTyped?.Invoke(i, c);
    }

    public void Show() => dialoguePanel.SetActive(true);

    public void Hide()
    {
        typewriter.Clear();
        HideChoices();
        dialoguePanel.SetActive(false);
    }


    public void Reset()
    {
        displayNameText.text = "???";
        // portraitAnimator.Play("default");
    }

    public void SetSpeaker(string name) => displayNameText.text = name;
    
    //     public void SetPortrait(string portraitId) => portraitAnimator.Play(portraitId);

    public void ShowLine(string line)
    {
        HideChoices();
        typewriter.Play(line);
    }

    public void SkipTyping() => typewriter.Skip();

    public void ShowChoices(IReadOnlyList<string> choices)
    {
        if (choices.Count > choicesUI.Length)
        {
            Debug.LogError("So many choices in Dialogue");
            return;
        }

        for (int i = 0; i < choicesUI.Length; i++)
        {
            bool active = i < choices.Count;
            choicesUI[i].SetActive(active);
            if (active) choiceTexts[i].text = choices[i];
        }

        StartCoroutine(SelectFirstChoice());
    }


    public void HideChoices()
    {
        foreach (GameObject choiceButton in choicesUI)
            choiceButton.SetActive(false);
    }

    IEnumerator SelectFirstChoice()
    {
        EventSystem.current.SetSelectedGameObject(null);
        yield return new WaitForEndOfFrame();
        EventSystem.current.SetSelectedGameObject(choicesUI[0].gameObject);
    }
}