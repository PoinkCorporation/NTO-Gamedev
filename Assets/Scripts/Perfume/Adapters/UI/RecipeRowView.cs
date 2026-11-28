using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class RecipeRowView : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI label;
    [SerializeField] Button removeButton;

    string ingredientId;

    public event Action<string, RecipeRowView> OnRemoved;

    public void SetEntry(RecipeEntryVM entry)
    {
        ingredientId = entry.IngredientId;
        label.text = string.IsNullOrWhiteSpace(entry.Name) ? entry.IngredientId : entry.Name;

        removeButton.onClick.RemoveAllListeners();
        removeButton.onClick.AddListener(OnRemoveClicked);
    }

    void OnRemoveClicked()
    {
        if (string.IsNullOrWhiteSpace(ingredientId)) return;
        OnRemoved?.Invoke(ingredientId, this);
    }
}
