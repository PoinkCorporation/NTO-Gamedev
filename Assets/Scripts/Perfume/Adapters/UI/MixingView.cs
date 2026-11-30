using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class MixingView : MonoBehaviour, IMixingView
{
    public event Action SubmitClicked;
    public event Action NextClicked;
    public event Action RestartClicked;
    public event Action ClientClicked;
    public event Action<string> IngredientClicked;
    public event Action<string> IngredientRemoved;

    [Header("Screen items")]
    [SerializeField] GameObject mixingScreen;
    [SerializeField] ClientView clientView;

    [Header("Economy")]
    [SerializeField] TextMeshProUGUI moneyText;
    [SerializeField] float moneyAnimationDuration = 0.5f;

    [Header("Recipe")]
    [SerializeField] Transform recipeBox;
    [SerializeField] GameObject recipeEntryPrefab;
    [SerializeField] TextMeshProUGUI validationText;

    [Header("Buttons")]
    [SerializeField] Button submitButton;
    [SerializeField] Button nextButton;
    [SerializeField] Button restartButton;

    [Header("Liquid")]
    [SerializeField] LiquidFlaskView flaskLiquid;

    [Header("Ingredients")]
    [SerializeField] GameObject IngredientViewPrefab;
    [SerializeField] Transform[] ingredientShelves;
    [SerializeField] int maxIngredientsOnShelf;

    [Header("Ingredient info")]
    [SerializeField] GameObject ingredientInfoScreen;
    [SerializeField] TextMeshProUGUI idText;
    [SerializeField] TextMeshProUGUI descriptionText;
    [SerializeField] Image ingredientImage;
    [SerializeField] float fadeDuration = 0.25f;

    [Header("Rating Screen")]
    [SerializeField] GameObject ratingScreen;
    [SerializeField] TextMeshProUGUI payoutText;
    [SerializeField] Animator starsAnimator;

    [Header("Ending screen")]
    [SerializeField] GameObject endingObject;
    [SerializeField] Image endingScreen;
    [SerializeField] Sprite goodEnding;
    [SerializeField] Sprite badEnding;
    [SerializeField] float endingFadeDuration = 0.75f;

    ClientFaceSpriteVM currentClientFaceSprites;
    Dictionary<string, Sprite> clientFaceSpriteCatalog;

    IngredientView[] currentIngredientViews;
    List<RecipeRowView> currentIngredientRows;
    Dictionary<string, Sprite> ingredientSprites;

    Coroutine fadeRoutine;
    Coroutine endingFadeRoutine;
    Coroutine moneyRoutine;
    Coroutine payoutRoutine;
    int displayedMoney;
    int victoryMoneyThreshold;
    int displayedPayout;
    bool moneyInitialized;

    void Awake()
    {
        if (submitButton != null)
        {
            submitButton.onClick.AddListener(OnSubmitClicked);
            submitButton.interactable = false;
        }

        if (nextButton != null)
        {
            nextButton.onClick.AddListener(OnNextClicked);
            nextButton.gameObject.SetActive(false);
        }

        if (restartButton != null)
            restartButton.onClick.AddListener(OnRestartClicked);

        if (recipeBox != null)
            recipeBox.gameObject.SetActive(false);

        if (clientView != null)
            clientView.Clicked += OnClientClicked;

        currentIngredientRows = new List<RecipeRowView>();
        CloseIngredientInfoImmediate();
        ShowValidation(string.Empty);

        if (mixingScreen != null)
            mixingScreen.SetActive(false);

        CloseEndingImmediate();
    }

    void OnDestroy()
    {
        if (submitButton != null)
            submitButton.onClick.RemoveListener(OnSubmitClicked);

        if (nextButton != null)
            nextButton.onClick.RemoveListener(OnNextClicked);

        if (restartButton != null)
            restartButton.onClick.RemoveListener(OnRestartClicked);

        if (clientView != null)
            clientView.Clicked -= OnClientClicked;

        CloseEndingImmediate();
    }

    void OnSubmitClicked() => SubmitClicked?.Invoke();
    void OnNextClicked() => NextClicked?.Invoke();
    void OnRestartClicked() => RestartClicked?.Invoke();
    void OnClientClicked() => ClientClicked?.Invoke();

    public void OnIngredientAdded(int drops, int budget, RecipeTintVM tint)
    {
        if (flaskLiquid != null)
            flaskLiquid.SetDrops(drops, budget, tint);
    }

    public void ShowValidation(string message)
    {
        if (validationText != null)
            validationText.text = message ?? string.Empty;
        else if (!string.IsNullOrWhiteSpace(message))
            Debug.LogWarning(message);
    }

    public void SetSubmitAvailable(bool available)
    {
        if (submitButton != null)
            submitButton.interactable = available;
    }

    public void SetNextAvailable(bool available)
    {
        if (nextButton != null)
            nextButton.gameObject.SetActive(available);
    }

    public void RenderIngredients(IReadOnlyList<IngredientCardVM> ingredients)
    {
        ClearIngredients();

        if (ingredients == null || ingredients.Count == 0 || IngredientViewPrefab == null || ingredientShelves == null || ingredientShelves.Length == 0)
            return;

        currentIngredientViews = new IngredientView[ingredients.Count];

        for (int i = 0; i < ingredients.Count; i++)
        {
            IngredientCardVM data = ingredients[i];
            IngredientView currentView = null;

            foreach (Transform shelf in ingredientShelves)
            {
                if (shelf == null || shelf.childCount >= Mathf.Max(1, maxIngredientsOnShelf))
                    continue;

                GameObject go = Instantiate(IngredientViewPrefab, shelf);
                currentView = go != null ? go.GetComponent<IngredientView>() : null;
                break;
            }

            if (currentView == null || data == null)
                continue;

            currentView.SetIngredient(data);
            currentView.SetIcon(GetSprite(data.Id));
            currentView.IngredientClicked += HandleIngredientClicked;
            currentView.IngredientPointed += SetIngredientInfo;
            currentView.IngredientUnpointed += CloseIngredientInfo;
            currentIngredientViews[i] = currentView;
        }
    }

    void HandleIngredientClicked(string ingredientId)
    {
        IngredientClicked?.Invoke(ingredientId);
    }

    public void RenderRecipe(IReadOnlyList<RecipeEntryVM> entries)
    {
        ClearRecipe();

        bool hasEntries = entries != null && entries.Count > 0;
        if (recipeBox != null)
            recipeBox.gameObject.SetActive(hasEntries);

        if (!hasEntries || recipeBox == null || recipeEntryPrefab == null)
            return;

        for (int i = 0; i < entries.Count; i++)
        {
            RecipeEntryVM entry = entries[i];
            GameObject go = Instantiate(recipeEntryPrefab, recipeBox);
            RecipeRowView row = go != null ? go.GetComponent<RecipeRowView>() : null;
            if (row == null)
                continue;

            RectTransform rect = row.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.anchoredPosition = new Vector2(225f, -i * 32f);
            }

            row.SetEntry(entry);
            row.OnRemoved += RemoveIngredient;
            currentIngredientRows.Add(row);
        }
    }

    public void CloseScreen()
    {
        if (mixingScreen != null)
            mixingScreen.SetActive(false);
    }

    public void OpenScreen()
    {
        if (mixingScreen != null)
            mixingScreen.SetActive(true);
    }

    public void ClientAppear(ClientFace face)
    {
        if (clientView != null)
            clientView.Appear(GetClientSprite(face));
    }

    public void ClientDisappear()
    {
        if (clientView != null)
            clientView.Disappear();
    }

    public void SetClientFaceSprites(ClientFaceSpriteVM sprites)
    {
        currentClientFaceSprites = sprites;
    }

    public void SetClientFace(ClientFace face)
    {
        if (clientView != null)
            clientView.SetFace(GetClientSprite(face));
    }

    public void Clear()
    {
        ClearIngredients();
        ClearRecipe();
    }

    public void SetMoney(int amount, int threshold)
    {
        amount = Mathf.Max(0, amount);
        victoryMoneyThreshold = Mathf.Max(0, threshold);
        if (moneyText == null)
            return;

        if (!moneyInitialized)
        {
            moneyInitialized = true;
            displayedMoney = amount;
            moneyText.text = FormatMoney(displayedMoney);
            return;
        }

        if (displayedMoney == amount)
        {
            moneyText.text = FormatMoney(displayedMoney);
            return;
        }

        if (moneyRoutine != null)
            StopCoroutine(moneyRoutine);

        moneyRoutine = StartCoroutine(AnimateMoney(amount));
    }

    string FormatMoney(int balance)
    {
        return victoryMoneyThreshold > 0
            ? $"{balance}/{victoryMoneyThreshold}"
            : balance.ToString();
    }

    public void OpenRatingScreen(int payout, int stars)
    {
        if (stars < 0 || stars > 3)
        {
            Debug.LogWarning($"Invalid stars value: {stars}");
            return;
        }

        if (ratingScreen == null)
        {
            Debug.LogWarning("Rating screen is not assigned.");
            return;
        }

        ratingScreen.SetActive(true);
        SetPayout(payout);
        if (starsAnimator != null)
            starsAnimator.SetInteger("Stars", stars);
    }

    public void CloseRatingScreen()
    {
        if (payoutRoutine != null)
        {
            StopCoroutine(payoutRoutine);
            payoutRoutine = null;
        }

        if (ratingScreen != null)
            ratingScreen.SetActive(false);

        displayedPayout = 0;
        if (payoutText != null)
            payoutText.text = "0";
    }

    public void ShowEnding(bool won)
    {
        if (endingObject == null || endingScreen == null)
        {
            Debug.LogWarning("Ending screen is not assigned.", this);
            return;
        }

        Sprite sprite = won ? goodEnding : badEnding;
        if (sprite == null)
        {
            Debug.LogWarning(won ? "Good ending sprite is not assigned." : "Bad ending sprite is not assigned.", this);
            return;
        }

        if (endingFadeRoutine != null)
            StopCoroutine(endingFadeRoutine);

        endingScreen.sprite = sprite;
        endingObject.SetActive(true);

        CanvasGroup canvasGroup = endingObject.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = endingObject.AddComponent<CanvasGroup>();

        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;
        endingFadeRoutine = StartCoroutine(EndingFadeTo(canvasGroup, 1f, true));
    }

    void CloseEndingImmediate()
    {
        if (endingFadeRoutine != null)
        {
            StopCoroutine(endingFadeRoutine);
            endingFadeRoutine = null;
        }

        if (endingObject == null)
            return;

        CanvasGroup canvasGroup = endingObject.GetComponent<CanvasGroup>();
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }

        endingObject.SetActive(false);
    }

    IEnumerator EndingFadeTo(CanvasGroup canvasGroup, float target, bool visible)
    {
        float start = canvasGroup.alpha;
        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, endingFadeDuration);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            canvasGroup.alpha = Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }

        canvasGroup.alpha = target;
        canvasGroup.blocksRaycasts = visible;
        canvasGroup.interactable = visible;

        if (!visible)
            endingObject.SetActive(false);

        endingFadeRoutine = null;
    }

    void SetPayout(int amount)
    {
        amount = Mathf.Max(0, amount);
        if (payoutText == null)
            return;

        if (payoutRoutine != null)
            StopCoroutine(payoutRoutine);

        displayedPayout = 0;
        payoutText.text = "0";
        payoutRoutine = StartCoroutine(AnimatePayout(amount));
    }

    IEnumerator AnimateMoney(int target)
    {
        int start = displayedMoney;
        float duration = Mathf.Max(0.01f, moneyAnimationDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = Mathf.SmoothStep(0f, 1f, t);
            displayedMoney = Mathf.RoundToInt(Mathf.Lerp(start, target, t));
            moneyText.text = FormatMoney(displayedMoney);
            yield return null;
        }

        displayedMoney = target;
        moneyText.text = FormatMoney(displayedMoney);
        moneyRoutine = null;
    }

    IEnumerator AnimatePayout(int target)
    {
        int start = displayedPayout;
        float duration = Mathf.Max(0.01f, moneyAnimationDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = Mathf.SmoothStep(0f, 1f, t);
            displayedPayout = Mathf.RoundToInt(Mathf.Lerp(start, target, t));
            payoutText.text = displayedPayout.ToString();
            yield return null;
        }

        displayedPayout = target;
        payoutText.text = displayedPayout.ToString();
        payoutRoutine = null;
    }

    void ClearIngredients()
    {
        if (currentIngredientViews == null)
            return;

        foreach (IngredientView view in currentIngredientViews)
        {
            if (view == null)
                continue;

            view.IngredientClicked -= HandleIngredientClicked;
            view.IngredientPointed -= SetIngredientInfo;
            view.IngredientUnpointed -= CloseIngredientInfo;
            Destroy(view.gameObject);
        }

        currentIngredientViews = null;
        CloseIngredientInfoImmediate();
    }

    void RemoveIngredient(string ingredientId, RecipeRowView row)
    {
        IngredientRemoved?.Invoke(ingredientId);

        if (row == null || currentIngredientRows == null || !currentIngredientRows.Remove(row))
            return;

        row.OnRemoved -= RemoveIngredient;
        Destroy(row.gameObject);
    }

    void ClearRecipe()
    {
        if (currentIngredientRows == null)
            return;

        foreach (RecipeRowView row in currentIngredientRows)
        {
            if (row == null)
                continue;

            row.OnRemoved -= RemoveIngredient;
            Destroy(row.gameObject);
        }

        currentIngredientRows.Clear();
    }

    void SetIngredientInfo(IngredientCardVM ingredient)
    {
        if (ingredient == null) return;
        if (ingredientInfoScreen == null || idText == null || ingredientImage == null) return;

        idText.text = string.IsNullOrWhiteSpace(ingredient.Name) ? ingredient.Id : ingredient.Name;
        ingredientImage.sprite = GetSprite(ingredient.Id);
        descriptionText.text = ingredient.Description ?? string.Empty;

        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);

        ingredientInfoScreen.SetActive(true);
        fadeRoutine = StartCoroutine(IngredientInfoFadeTo(1f, true));
    }

    IEnumerator IngredientInfoFadeTo(float target, bool visible)
    {
        if (ingredientInfoScreen == null)
            yield break;

        CanvasGroup canvasGroup = ingredientInfoScreen.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            ingredientInfoScreen.SetActive(visible);
            fadeRoutine = null;
            yield break;
        }

        if (visible)
            ingredientInfoScreen.SetActive(true);

        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;

        float start = canvasGroup.alpha;
        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, fadeDuration);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            canvasGroup.alpha = Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }

        canvasGroup.alpha = target;
        canvasGroup.blocksRaycasts = visible;
        canvasGroup.interactable = visible;

        if (!visible)
            ingredientInfoScreen.SetActive(false);

        fadeRoutine = null;
    }

    void CloseIngredientInfo()
    {
        if (ingredientInfoScreen == null || !ingredientInfoScreen.activeSelf)
            return;

        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);

        fadeRoutine = StartCoroutine(IngredientInfoFadeTo(0f, false));
    }

    void CloseIngredientInfoImmediate()
    {
        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }

        if (ingredientInfoScreen == null)
            return;

        CanvasGroup canvasGroup = ingredientInfoScreen.GetComponent<CanvasGroup>();
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }

        ingredientInfoScreen.SetActive(false);
    }

    public void SetIngredientVisuals(IReadOnlyList<IngredientSO> sources, IReadOnlyList<Ingredient> domainIngredients)
    {
        ingredientSprites = new Dictionary<string, Sprite>();
        if (sources == null || domainIngredients == null)
            return;

        int count = Math.Min(sources.Count, domainIngredients.Count);
        for (int i = 0; i < count; i++)
        {
            IngredientSO source = sources[i];
            Ingredient domain = domainIngredients[i];
            if (source == null || domain == null || string.IsNullOrWhiteSpace(domain.Id))
                continue;
            if (!ingredientSprites.ContainsKey(domain.Id))
                ingredientSprites.Add(domain.Id, source.Icon);
        }
    }

    public void SetClientFaceSpriteCatalog(IReadOnlyDictionary<string, Sprite> catalog)
    {
        clientFaceSpriteCatalog = catalog != null
            ? new Dictionary<string, Sprite>(catalog, StringComparer.Ordinal)
            : new Dictionary<string, Sprite>(StringComparer.Ordinal);
    }

    Sprite GetSprite(string ingredientId)
    {
        if (string.IsNullOrWhiteSpace(ingredientId) || ingredientSprites == null)
            return null;

        ingredientSprites.TryGetValue(ingredientId, out Sprite sprite);
        return sprite;
    }

    Sprite GetSpriteByKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key) || clientFaceSpriteCatalog == null)
            return null;

        clientFaceSpriteCatalog.TryGetValue(key, out Sprite sprite);
        return sprite;
    }

    Sprite GetClientSprite(ClientFace face)
    {
        string key;
        switch (face)
        {
            case ClientFace.Angry:
                key = currentClientFaceSprites.AngryKey;
                break;
            case ClientFace.Talking:
                key = currentClientFaceSprites.TalkingKey;
                break;
            case ClientFace.Happy:
                key = currentClientFaceSprites.HappyKey;
                break;
            case ClientFace.Silent:
            case ClientFace.None:
            default:
                key = currentClientFaceSprites.SilentKey;
                break;
        }

        Sprite sprite = GetSpriteByKey(key);
        if (sprite != null)
            return sprite;

        return GetSpriteByKey(currentClientFaceSprites.SilentKey);
    }
}
