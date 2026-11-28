using System;
using System.Collections.Generic;
using UnityEngine;

public interface IMixingView
{
    event Action SubmitClicked;
    event Action NextClicked;
    event Action ClientClicked;
    event Action<Ingredient> IngredientClicked;
    event Action<Ingredient> IngredientRemoved;

    void OnIngredientAdded(int drops, int budget, IngredientTint tint);
    
    void SetSubmitAvailable(bool available);
    void SetNextAvailable(bool available);
    
    void RenderIngredients(IReadOnlyList<IngredientViewData> ingredients);
    void RenderRecipe(IReadOnlyList<RecipeEntry> entries);
    void Clear();
    void ShowValidation(string message);

    void CloseScreen();
    void OpenScreen();
    
    void ClientAppear(Sprite sprite);
    void ClientDisappear();
    void SetClientFace(Sprite sprite);
    
    void SetMoney(int amount);

    void OpenRatingScreen(int payout, int stars);
    void CloseRatingScreen();
}