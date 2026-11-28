using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class IngredientView : ObjectWithOutline, IPointerClickHandler
{
    public event Action<Ingredient> IngredientClicked;
    public event Action<IngredientViewData> IngredientPointed;
    public event Action IngredientUnpointed;

    Ingredient ingredient;
    Sprite sprite;

    protected override void Awake()
    {
        base.Awake();
    }

    public override void OnPointerEnter(PointerEventData e)
    {
        IngredientPointed?.Invoke(new IngredientViewData(ingredient, sprite));
        base.OnPointerEnter(e);
    }

    public override void OnPointerExit(PointerEventData eventData)
    {
        IngredientUnpointed?.Invoke();
        base.OnPointerExit(eventData);
    }

    public void OnPointerClick(PointerEventData e)
    {
        IngredientClicked?.Invoke(ingredient);
    }

    public void SetIngredient(Ingredient ingredient)
    {
        if (ingredient == null)
            return;

        this.ingredient = ingredient;
    }

    public void SetIcon(Sprite sprite)
    {
        if (sprite == null)
            return;

        Image image = OutlineGraphic as Image ?? GetComponent<Image>();
        if (image == null)
            return;

        this.sprite = sprite;
        image.sprite = this.sprite;
        RefreshOutlineTexelSize();
        ApplyOutlineProperties();
    }
}
