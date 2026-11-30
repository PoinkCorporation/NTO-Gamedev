using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public sealed class IngredientView : ObjectWithOutline, IPointerClickHandler
{
    public event Action<string> IngredientClicked;
    public event Action<IngredientCardVM> IngredientPointed;
    public event Action IngredientUnpointed;

    IngredientCardVM ingredient;
    Sprite sprite;

    public void SetIngredient(IngredientCardVM value)
    {
        if (value == null) return;
        ingredient = value;
    }

    public void SetIcon(Sprite newSprite)
    {
        if (newSprite == null) return;

        Image image = GetComponent<Image>();
        sprite = newSprite;
        PrepareForSpriteChange();
        image.sprite = sprite;
        RefreshAlphaHitTest();
        RefreshOutlineTexelSize();
        ApplyOutlineProperties();
    }

    public override void OnPointerEnter(PointerEventData eventData)
    {
        base.OnPointerEnter(eventData);
        if (ingredient != null)
            IngredientPointed?.Invoke(ingredient);
    }

    public override void OnPointerExit(PointerEventData eventData)
    {
        base.OnPointerExit(eventData);
        IngredientUnpointed?.Invoke();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (ingredient != null)
            IngredientClicked?.Invoke(ingredient.Id);
    }
}
