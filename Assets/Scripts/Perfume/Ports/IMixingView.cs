using System;
using System.Collections.Generic;

public interface IMixingView
{
    event Action SubmitClicked;
    event Action NextClicked;
    event Action ClientClicked;
    event Action<string> IngredientClicked;
    event Action<string> IngredientRemoved;

    void OnIngredientAdded(int drops, int budget, RecipeTintVM tint);
    void SetSubmitAvailable(bool available);
    void SetNextAvailable(bool available);

    void RenderIngredients(IReadOnlyList<IngredientCardVM> ingredients);
    void RenderRecipe(IReadOnlyList<RecipeEntryVM> entries);
    void Clear();
    void ShowValidation(string message);

    void CloseScreen();
    void OpenScreen();

    void SetClientFace(ClientFace face);
    void ClientAppear(ClientFace face);
    void ClientDisappear();

    void SetMoney(int amount);
    void OpenRatingScreen(int payout, int stars);
    void CloseRatingScreen();
}

public enum ClientFace
{
    None,
    Silent,
    Angry,
    Talking
}
