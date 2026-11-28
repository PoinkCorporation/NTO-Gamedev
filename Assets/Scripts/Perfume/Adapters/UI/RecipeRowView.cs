using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public sealed class RecipeRowView : MonoBehaviour
{
    public event Action<Ingredient, RecipeRowView> OnRemoved;

    [SerializeField] TMP_Text label;
    [SerializeField] Button removeButton;

    Ingredient ingredient;

    public void SetIngredient(Ingredient ingredient)
    {
        if (ingredient == null || label == null || removeButton == null)
            return;

        this.ingredient = ingredient;
        label.text = ingredient.Id;
        removeButton.onClick.RemoveListener(OnRemoveClicked);
        removeButton.onClick.AddListener(OnRemoveClicked);
    }

    void OnDestroy()
    {
        if (removeButton != null)
            removeButton.onClick.RemoveListener(OnRemoveClicked);
    }

    void OnRemoveClicked() => OnRemoved?.Invoke(ingredient, this);
}
