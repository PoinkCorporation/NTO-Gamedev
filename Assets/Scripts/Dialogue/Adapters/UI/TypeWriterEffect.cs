using System;
using System.Collections;
using TMPro;
using UnityEngine;

public sealed class TypeWriterEffect : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI text;
    [SerializeField] float typingSpeed = 0.04f;

    public event Action Completed;
    public event Action<int, char> CharacterTyped;

    Coroutine routine;

    public void Play(string line)
    {
        Stop();
        text.text = line;
        text.maxVisibleCharacters = 0;
        routine = StartCoroutine(Type(line));
    }

    public void Skip()
    {
        if (routine == null) return;
        Stop();
        text.maxVisibleCharacters = int.MaxValue;
        Completed?.Invoke();
    }

    public void Stop()
    {
        if (routine == null) return;
        StopCoroutine(routine);
        routine = null;
    }

    public void Clear()
    {
        Stop();
        text.text = "";
        text.maxVisibleCharacters = 0;
    }

    IEnumerator Type(string line)
    {
        bool inRichText = false;
        foreach (char letter in line)
        {
            if (letter == '<' || inRichText)
                inRichText = letter != '>';
            else
            {
                CharacterTyped?.Invoke(text.maxVisibleCharacters, letter);
                text.maxVisibleCharacters++;
                yield return new WaitForSeconds(typingSpeed);
            }
        }
        routine = null;
        Completed?.Invoke();
    }
}