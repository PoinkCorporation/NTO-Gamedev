using System;
using System.Collections.Generic;

public interface IMixingView
{
    event Action SubmitClicked;
    event Action NextClicked;
    event Action RestartClicked;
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

    void SetClientFaceSprites(ClientFaceSpriteVM sprites);
    void SetClientFace(ClientFace face);
    void ClientAppear(ClientFace face);
    void ClientDisappear();

    void SetMoney(int amount, int victoryThreshold);
    void OpenRatingScreen(int payout, int stars);
    void CloseRatingScreen();
    void ShowEnding(bool won);
}

public enum ClientFace
{
    None,
    Silent,
    Angry,
    Talking,
    Happy
}

public readonly struct ClientFaceSpriteVM
{
    public string SilentKey { get; }
    public string AngryKey { get; }
    public string TalkingKey { get; }
    public string HappyKey { get; }

    public ClientFaceSpriteVM(string silentKey, string angryKey, string talkingKey, string happyKey)
    {
        SilentKey = silentKey ?? string.Empty;
        AngryKey = angryKey ?? string.Empty;
        TalkingKey = talkingKey ?? string.Empty;
        HappyKey = happyKey ?? string.Empty;
    }

    public static ClientFaceSpriteVM Empty =>
        new ClientFaceSpriteVM(string.Empty, string.Empty, string.Empty, string.Empty);

    public static string BuildKey(int clientIndex, string face)
    {
        return $"client_{Math.Max(0, clientIndex)}_{face}";
    }
}
