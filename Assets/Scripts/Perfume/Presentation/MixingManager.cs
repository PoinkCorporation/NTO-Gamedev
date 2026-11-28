using System;
using System.Collections.Generic;
using Ink.UnityIntegration;
using UnityEngine;

public sealed class MixingManager : MonoBehaviour
{
    const int DefaultDrops = 1;

    [Header("Dependencies")]
    [SerializeField] MixingView viewComponent;
    [SerializeField] ScentDatabaseSO databaseAsset;
    [SerializeField] ClientSO[] clients;

    [Header("Dialogue")]
    [SerializeField] DialogueManager dialogue;

    [Header("Audio")]
    [SerializeField] SfxPlayer sfxPlayer;

    readonly RecipeValidator validator = new RecipeValidator();

    OrderFlow order;
    Recipe recipe;
    ScentDatabase database;
    ScentEvaluator evaluator;
    EvaluationResult lastResult;
    List<IngredientViewData> presentationIngredients;

    bool introFinished;
    bool resultReady;

    IMixingView View => viewComponent;
    ClientRequest CurrentClient => order != null ? order.Current : null;

    bool CanMix => CurrentClient != null && recipe != null && introFinished && !resultReady && (dialogue == null || !dialogue.IsRunning);
    bool CanSubmit => CanMix && recipe.TotalDrops >= CurrentClient.Limits.DropBudget;

    Wallet wallet;

    void Awake()
    {
        if (viewComponent == null)
            throw new InvalidOperationException("MixingManager requires a MixingView.");

        if (databaseAsset == null)
            throw new InvalidOperationException("MixingManager requires a ScentDatabaseSO.");

        if (clients == null || clients.Length == 0)
            throw new InvalidOperationException("MixingManager requires at least one client.");

        database = databaseAsset.Build();
        if (database.Ingredients.Count == 0)
            throw new InvalidOperationException("ScentDatabaseSO has no ingredients.");

        presentationIngredients = new List<IngredientViewData>();
        for (int i = 0; i < databaseAsset.Ingredients.Length; i++)
        {
            IngredientSO source = databaseAsset.Ingredients[i];
            presentationIngredients.Add(new IngredientViewData(database.Ingredients[i], source.Icon));
        }

        evaluator = new ScentEvaluator(database);

        var requests = new List<ClientRequest>();
        foreach (ClientSO client in clients)
        {
            if (client == null)
                throw new InvalidOperationException("MixingManager has an empty client slot.");

            requests.Add(client.ToDomain());
        }

        order = new OrderFlow(requests);
        wallet = new Wallet();
    }

    void Start()
    {
        if (viewComponent == null)
            return;
        
        View.IngredientClicked += OnIngredientClicked;
        View.IngredientRemoved += OnRemoveClicked;
        View.SubmitClicked += OnSubmitClicked;
        View.NextClicked += OnNextClicked;

        View.ClientClicked += OnClientClicked;

        View.SetMoney(0);

        if (dialogue != null)
            dialogue.FaceChanged += OnFaceChanged;

        PrepareClient();
    }

    void OnDestroy()
    {
        if (viewComponent == null)
            return;

        View.IngredientClicked -= OnIngredientClicked;
        View.IngredientRemoved -= OnRemoveClicked;
        View.SubmitClicked -= OnSubmitClicked;
        View.NextClicked -= OnNextClicked;

        View.ClientClicked -= OnClientClicked;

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

        recipe = new Recipe();
        lastResult = null;
        resultReady = false;
        introFinished = false;

        View.ShowValidation(string.Empty);
        View.CloseRatingScreen();
        View.RenderIngredients(Array.Empty<IngredientViewData>());
        View.RenderRecipe(recipe.Entries);
        View.OnIngredientAdded(0, client.Limits.DropBudget, recipe.BlendTint());
        RefreshButtons();
        View.CloseScreen();
        View.ClientAppear(clients[order.Index].SilentSprite);
    }

    void OnClientClicked()
    {
        if (CurrentClient == null || introFinished || resultReady || (dialogue != null && dialogue.IsRunning))
            return;

        StartIntro(CurrentClient);
    }

    void StartIntro(ClientRequest client)
    {
        RefreshButtons();

        InkFile introInk = clients[order.Index].IntroInk;
        if (dialogue == null || introInk == null)
        {
            introFinished = true;
            ShowIngredients();
            RefreshButtons();
            View.OpenScreen();
            return;
        }

        View.CloseScreen();
        SetClientVariables(client);
        dialogue.EnterDialogueMode(introInk, OnIntroFinished);
    }

    void OnFaceChanged(string faceId)
    {
        if (string.IsNullOrWhiteSpace(faceId)) return;
        if (order == null || order.Index < 0 || order.Index >= clients.Length) return;

        ClientSO client = clients[order.Index];
        Sprite sprite = faceId.Trim().ToLowerInvariant() switch
        {
            "silent" => client.SilentSprite,
            "angry" => client.AngrySprite,
            "talking" => client.TalkingSprite,
            _ => null
        };
        
        if (sprite != null) View.SetClientFace(sprite);
        else Debug.LogWarning("Unknown face id");
    }

    void SetClientVariables(ClientRequest client)
    {
        dialogue.SetVariable("client_id", client.ClientId);
        dialogue.SetVariable("desired_notes", client.Desired.ToString());
        dialogue.SetVariable("avoided_families", JoinFamilies(client.AvoidedFamilies));
        dialogue.SetVariable("liked_families", JoinFamilies(client.LikedFamilies));
        dialogue.SetVariable("base_fee", client.BaseFee);
        dialogue.SetVariable("min_stars", client.MinStars);
    }

    static string JoinFamilies(IReadOnlyCollection<ScentFamily> families)
    {
        if (families == null || families.Count == 0)
            return "нет";

        var names = new List<string>();
        foreach (ScentFamily family in families)
            names.Add(FamilyName(family));

        return string.Join(", ", names);
    }

    static string FamilyName(ScentFamily family)
    {
        switch (family)
        {
            case ScentFamily.SeaSalt: return "Морская соль";
            case ScentFamily.Thunderstorm: return "Гроза";
            case ScentFamily.Rust: return "Ржавчина";
            case ScentFamily.Rose: return "Роза";
            case ScentFamily.OldPaper: return "Старая бумага";
            case ScentFamily.Ash: return "Пепел";
            case ScentFamily.CottonCandy: return "Сахарная вата";
            case ScentFamily.WetEarth: return "Мокрая земля";
            case ScentFamily.Tear: return "Слеза";
            default: return family.ToString();
        }
    }

    void OnIntroFinished()
    {
        introFinished = true;
        ShowIngredients();
        RefreshButtons();
        View.OpenScreen();
    }

    void ShowIngredients()
    {
        View.RenderIngredients(presentationIngredients);
    }

    void RefreshButtons()
    {
        View.SetSubmitAvailable(CanSubmit);
        View.SetNextAvailable(resultReady && (dialogue == null || !dialogue.IsRunning));
    }

    void OnRecipeChanged()
    {
        lastResult = null;
        resultReady = false;
        View.ShowValidation(string.Empty);
        View.RenderRecipe(recipe.Entries);
        View.OnIngredientAdded(recipe.TotalDrops, CurrentClient.Limits.DropBudget, recipe.BlendTint());
        RefreshButtons();
    }

    void OnIngredientClicked(Ingredient ingredient)
    {
        if (!CanMix || recipe.TotalDrops + 1 > CurrentClient.Limits.DropBudget)
            return;

        RecipeEntry? entry = recipe.GetEntry(ingredient);

        if (entry != null && entry.Value.Drops >= CurrentClient.Limits.MaxDrops)
            return;

        if (entry != null)
            recipe.SetDrops(ingredient, entry.Value.Drops + 1);
        else
            recipe.Add(ingredient, DefaultDrops);

        if (sfxPlayer != null)
            sfxPlayer.PlayPour();

        OnRecipeChanged();

        Debug.Log("Added: " + ingredient.Id);
    }

    void OnRemoveClicked(Ingredient ingredient)
    {
        if (!CanMix || ingredient == null || !recipe.Remove(ingredient))
            return;

        if (sfxPlayer != null)
            sfxPlayer.PlayRemove();

        OnRecipeChanged();
    }

    void OnSubmitClicked()
    {
        if (!CanSubmit)
            return;

        if (recipe == null || CurrentClient == null)
        {
            View.ShowValidation("Нет активного заказа.");
            return;
        }

        ValidationReport report = validator.Validate(recipe, CurrentClient);
        if (!report.IsValid)
        {
            lastResult = null;
            resultReady = false;
            RefreshButtons();
            View.ShowValidation(report.Summary);
            Debug.LogWarning("Invalid recipe: " + report.Summary);
            return;
        }

        View.ShowValidation(string.Empty);
        lastResult = evaluator.Evaluate(recipe, CurrentClient);
        Debug.Log("Recipe submitted: " + lastResult.Stars + " stars, score " + lastResult.Score.ToString("0.00"));
        StartResult(lastResult);
    }

    void StartResult(EvaluationResult result)
    {
        resultReady = true;
        RefreshButtons();

        InkFile resultInk = clients[order.Index].ResultInk;
        if (dialogue == null || resultInk == null)
        {
            OnResultFinished();
            return;
        }

        View.CloseScreen();
        SetResultVariables(result);
        dialogue.EnterDialogueMode(resultInk, OnResultFinished);
    }

    void SetResultVariables(EvaluationResult result)
    {
        dialogue.SetVariable("result_stars", result.Stars);
        dialogue.SetVariable("result_score", result.Score);
        dialogue.SetVariable("result_feedback", JoinFamilies(result.FeedbackKeys));
    }

    void OnResultFinished()
    {
        if (lastResult == null)
        {
            resultReady = false;
            RefreshButtons();
            return;
        }

        View.OpenRatingScreen(lastResult.Payout, lastResult.Stars);
        RefreshButtons();
    }

    void OnNextClicked()
    {
        NextClient();
    }

    public void NextClient()
    {
        if (!resultReady || (dialogue != null && dialogue.IsRunning))
            return;

        if (lastResult != null)
        {
            int payout = lastResult.Payout;
            wallet.Add(payout);

            if (payout > 0 && sfxPlayer != null)
                sfxPlayer.PlayMoney();

            View.SetMoney(wallet.Balance);
            lastResult = null;
        }

        resultReady = false;
        introFinished = false;
        View.CloseRatingScreen();
        View.Clear();

        if (order.HasNext)
        {
            View.ClientDisappear();
            PrepareClient();
            return;
        }

        Finish();
    }

    void Finish()
    {
        introFinished = false;
        resultReady = false;
        lastResult = null;
        recipe = new Recipe();

        View.CloseRatingScreen();
        View.Clear();
        View.ClientDisappear();
        View.RenderIngredients(Array.Empty<IngredientViewData>());
        View.RenderRecipe(Array.Empty<RecipeEntry>());
        View.OnIngredientAdded(0, 1, null);
        View.ShowValidation("Все клиенты обслужены.");
        View.CloseScreen();
        RefreshButtons();
        Debug.Log("All clients completed.");
    }
}
