using System;
using System.Collections.Generic;

public sealed class MixingSession
{
    readonly IMixingView view;
    readonly IDialogueGateway dialogue;
    readonly ISfxGateway sfx;
    readonly IIngredientCatalog ingredients;
    readonly IClientProfileProvider clientProfiles;
    readonly IFamilyNameProvider familyNames;
    readonly RecipeValidator validator;
    readonly ScentEvaluator evaluator;
    readonly OrderFlow order;
    readonly Wallet wallet;
    readonly int victoryMoneyThreshold;

    Recipe recipe;
    EvaluationResult lastResult;
    bool introFinished;
    bool resultReady;
    bool finished;
    bool won;

    public MixingSession(
        IMixingView view,
        IDialogueGateway dialogue,
        ISfxGateway sfx,
        IIngredientCatalog ingredients,
        IClientProfileProvider clientProfiles,
        IFamilyNameProvider familyNames,
        RecipeValidator validator,
        ScentEvaluator evaluator,
        OrderFlow order,
        Wallet wallet,
        int victoryMoneyThreshold)
    {
        this.view = view ?? throw new ArgumentNullException(nameof(view));
        this.dialogue = dialogue;
        this.sfx = sfx;
        this.ingredients = ingredients ?? throw new ArgumentNullException(nameof(ingredients));
        this.clientProfiles = clientProfiles;
        this.familyNames = familyNames;
        this.validator = validator ?? throw new ArgumentNullException(nameof(validator));
        this.evaluator = evaluator ?? throw new ArgumentNullException(nameof(evaluator));
        this.order = order ?? throw new ArgumentNullException(nameof(order));
        this.wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
        this.victoryMoneyThreshold = victoryMoneyThreshold < 0 ? 0 : victoryMoneyThreshold;
    }

    public int VictoryMoneyThreshold => victoryMoneyThreshold;
    public bool Won => won;

    ClientRequest CurrentClient => order != null ? order.Current : null;
    ClientProfile CurrentProfile => clientProfiles != null ? clientProfiles.GetProfile(order.Index) : new ClientProfile(false, false);
    bool DialogueRunning => dialogue != null && dialogue.IsRunning;
    bool CanMix => !finished && CurrentClient != null && recipe != null && introFinished && !resultReady && !DialogueRunning;
    bool CanSubmit => CanMix && recipe.TotalDrops >= CurrentClient.Limits.DropBudget;

    public void Start()
    {
        view.IngredientClicked += OnIngredientClicked;
        view.IngredientRemoved += OnRemoveClicked;
        view.SubmitClicked += OnSubmitClicked;
        view.NextClicked += OnNextClicked;
        view.ClientClicked += OnClientClicked;

        if (dialogue != null)
            dialogue.FaceChanged += OnFaceChanged;

        view.SetMoney(wallet.Balance, VictoryMoneyThreshold);
        PrepareClient();
    }

    public void Dispose()
    {
        view.IngredientClicked -= OnIngredientClicked;
        view.IngredientRemoved -= OnRemoveClicked;
        view.SubmitClicked -= OnSubmitClicked;
        view.NextClicked -= OnNextClicked;
        view.ClientClicked -= OnClientClicked;

        if (dialogue != null)
            dialogue.FaceChanged -= OnFaceChanged;
    }

    void PrepareClient()
    {
        if (!order.TryMoveNext(out ClientRequest client))
        {
            Finish();
            return;
        }

        finished = false;
        won = false;
        recipe = new Recipe();
        lastResult = null;
        resultReady = false;
        introFinished = false;

        view.ShowValidation(string.Empty);
        view.CloseRatingScreen();
        view.RenderIngredients(Array.Empty<IngredientCardVM>());
        view.RenderRecipe(Array.Empty<RecipeEntryVM>());
        view.OnIngredientAdded(0, client.Limits.DropBudget, RecipeTintVM.Empty);
        RefreshButtons();
        view.CloseScreen();
        view.SetClientFaceSprites(CurrentProfile.Sprites);
        view.ClientAppear(ClientFace.Silent);
    }

    void OnClientClicked()
    {
        if (finished || CurrentClient == null || introFinished || resultReady || DialogueRunning)
            return;

        RefreshButtons();
        if (dialogue == null || !CurrentProfile.HasIntro)
        {
            EnterMixingState();
            return;
        }

        view.CloseScreen();
        dialogue.SetClientVariables(CurrentClient, familyNames);
        dialogue.EnterIntro(order.Index, OnIntroFinished);
    }

    void OnIntroFinished() => EnterMixingState();

    void EnterMixingState()
    {
        introFinished = true;
        view.RenderIngredients(ingredients.Cards);
        RefreshButtons();
        view.OpenScreen();
    }

    void OnFaceChanged(ClientFace face)
    {
        if (face == ClientFace.None) return;
        view.SetClientFace(face);
    }

    void RefreshButtons()
    {
        view.SetSubmitAvailable(CanSubmit);
        view.SetNextAvailable(!finished && resultReady && !DialogueRunning);
    }

    void OnRecipeChanged()
    {
        lastResult = null;
        resultReady = false;
        view.ShowValidation(string.Empty);
        view.RenderRecipe(BuildRecipeVM());
        view.OnIngredientAdded(recipe.TotalDrops, CurrentClient.Limits.DropBudget, ToTintVM(recipe.BlendTint()));
        RefreshButtons();
    }

    void OnIngredientClicked(string ingredientId)
    {
        if (!CanMix || string.IsNullOrWhiteSpace(ingredientId) || !ingredients.TryGet(ingredientId, out Ingredient ingredient))
            return;

        if (recipe.TotalDrops + 1 > CurrentClient.Limits.DropBudget)
        {
            view.ShowValidation("Бюджет капель уже заполнен.");
            return;
        }

        RecipeEntry? entry = recipe.GetEntry(ingredient);
        if (entry != null && entry.Value.Drops >= CurrentClient.Limits.MaxDrops)
        {
            view.ShowValidation("Достигнут лимит капель для этого ингредиента.");
            return;
        }

        if (entry != null)
            recipe.SetDrops(ingredient, entry.Value.Drops + 1);
        else
            recipe.Add(ingredient, 1);

        sfx?.PlayPour();
        OnRecipeChanged();
    }

    void OnRemoveClicked(string ingredientId)
    {
        if (!CanMix || string.IsNullOrWhiteSpace(ingredientId) || !ingredients.TryGet(ingredientId, out Ingredient ingredient))
            return;
        if (!recipe.Remove(ingredient))
            return;

        sfx?.PlayRemove();
        OnRecipeChanged();
    }

    void OnSubmitClicked()
    {
        if (!CanMix || recipe == null || CurrentClient == null)
            return;

        ValidationReport report = validator.Validate(recipe, CurrentClient);
        if (!report.IsValid)
        {
            lastResult = null;
            resultReady = false;
            RefreshButtons();
            view.ShowValidation(ValidationMessageMapper.ToUserMessage(report));
            return;
        }

        view.ShowValidation(string.Empty);
        lastResult = evaluator.Evaluate(recipe, CurrentClient);
        StartResult(lastResult);
    }

    void StartResult(EvaluationResult result)
    {
        resultReady = true;
        RefreshButtons();

        if (dialogue == null || !CurrentProfile.HasResult)
        {
            OnResultFinished();
            return;
        }

        view.CloseScreen();
        dialogue.SetResultVariables(result, familyNames);
        dialogue.EnterResult(order.Index, OnResultFinished);
    }

    void OnResultFinished()
    {
        if (lastResult == null)
        {
            resultReady = false;
            RefreshButtons();
            return;
        }

        view.OpenRatingScreen(lastResult.Payout, lastResult.Stars);
        RefreshButtons();
    }

    void OnNextClicked()
    {
        if (finished || !resultReady || DialogueRunning)
            return;

        if (lastResult != null)
        {
            int payout = Math.Max(0, lastResult.Payout);
            if (payout > 0)
            {
                wallet.Add(payout);
                sfx?.PlayMoney();
            }

            view.SetMoney(wallet.Balance, VictoryMoneyThreshold);
            lastResult = null;
        }

        resultReady = false;
        introFinished = false;
        view.CloseRatingScreen();
        view.Clear();

        if (order.HasNext)
        {
            view.OnIngredientAdded(0, 1, RecipeTintVM.Empty);
            PrepareClient();
            return;
        }

        Finish();
    }

    void Finish()
    {
        finished = true;
        won = wallet.Balance >= victoryMoneyThreshold;
        introFinished = false;
        resultReady = false;
        lastResult = null;
        recipe = new Recipe();

        view.CloseRatingScreen();
        view.Clear();
        view.ClientDisappear();
        view.RenderIngredients(Array.Empty<IngredientCardVM>());
        view.RenderRecipe(Array.Empty<RecipeEntryVM>());
        view.OnIngredientAdded(0, 1, RecipeTintVM.Empty);
        view.ShowValidation("Все клиенты обслужены.");
        view.CloseScreen();
        RefreshButtons();
        view.ShowEnding(won);
    }

    IReadOnlyList<RecipeEntryVM> BuildRecipeVM()
    {
        IReadOnlyList<RecipeEntry> entries = recipe.Entries;
        var vm = new RecipeEntryVM[entries.Count];
        for (int i = 0; i < entries.Count; i++)
        {
            RecipeEntry entry = entries[i];
            string id = entry.Ingredient != null ? entry.Ingredient.Id : string.Empty;
            vm[i] = new RecipeEntryVM(id, id, entry.Drops);
        }

        return vm;
    }

    static RecipeTintVM ToTintVM(IngredientTint tint)
    {
        return tint == null ? RecipeTintVM.Empty : new RecipeTintVM(tint.R, tint.G, tint.B);
    }
}

public interface IDialogueGateway
{
    event Action<ClientFace> FaceChanged;
    bool IsRunning { get; }
    void SetClientVariables(ClientRequest client, IFamilyNameProvider familyNames);
    void SetResultVariables(EvaluationResult result, IFamilyNameProvider familyNames);
    void EnterIntro(int clientIndex, Action onFinished);
    void EnterResult(int clientIndex, Action onFinished);
}

public interface ISfxGateway
{
    void PlayPour();
    void PlayRemove();
    void PlayMoney();
}
