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
    public event Action ClientClicked;
    public event Action<Ingredient> IngredientClicked;
    public event Action<Ingredient> IngredientRemoved;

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
    [SerializeField] float fadeDuration;

    [Header("Rating Screen")]
    [SerializeField] GameObject ratingScreen;
    [SerializeField] TextMeshProUGUI payoutText;
    [SerializeField] Animator starsAnimator;

    IngredientView[] currentIngredientViews;
    List<RecipeRowView> currentIngredientRows;

    Coroutine fadeRoutine;

    Coroutine moneyRoutine;
    Coroutine payoutRoutine;
    int displayedMoney;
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

        if (recipeBox != null)
            recipeBox.gameObject.SetActive(false);

        if (clientView != null)
            clientView.Clicked += OnClientClicked;

        currentIngredientRows = new List<RecipeRowView>();
        if (ingredientInfoScreen != null)
            ingredientInfoScreen.SetActive(false);

        if (validationText != null)
            validationText.text = string.Empty;

        mixingScreen.SetActive(false);
    }

    void OnDestroy()
    {
        if (submitButton != null)
            submitButton.onClick.RemoveListener(OnSubmitClicked);

        if (nextButton != null)
            nextButton.onClick.RemoveListener(OnNextClicked);

        if (clientView != null)
            clientView.Clicked -= OnClientClicked;
    }

    void OnSubmitClicked() => SubmitClicked?.Invoke();

    void OnNextClicked() => NextClicked?.Invoke();

    void OnClientClicked() => ClientClicked?.Invoke();

    public void OnIngredientAdded(int drops, int budget, IngredientTint tint)
    {
        flaskLiquid.SetDrops(drops, budget, tint);
    }

    public void ShowValidation(string message)
    {
        if (validationText == null)
            return;

        validationText.text = message ?? string.Empty;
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

    public void RenderIngredients(IReadOnlyList<IngredientViewData> ingredients)
    {
        ClearIngredients();

        if (ingredients == null || ingredients.Count == 0)
            return;

        if (IngredientViewPrefab == null || ingredientShelves.Length == 0)
            return;

        currentIngredientViews = new IngredientView[ingredients.Count];

        for (int i = 0; i < ingredients.Count; i++)
        {
            IngredientViewData data = ingredients[i];

            IngredientView currentView = null;
            
            foreach (Transform shelf in ingredientShelves)
            {
                if (shelf.childCount >= maxIngredientsOnShelf)
                    continue;
                
                currentView = Instantiate(IngredientViewPrefab, shelf).GetComponent<IngredientView>();
                break;
            }

            if (currentView == null)
                continue;

            currentView.SetIngredient(data.Ingredient);
            currentView.SetIcon(data.Sprite);
            currentView.IngredientClicked += IngredientClicked;
            currentView.IngredientPointed += SetIngredientInfo;
            currentView.IngredientUnpointed += CloseIngredientInfo;
            currentIngredientViews[i] = currentView;
        }
    }

    public void RenderRecipe(IReadOnlyList<RecipeEntry> entries)
    {
        ClearRecipe();

        bool hasEntries = entries != null && entries.Count > 0;
        if (recipeBox != null)
            recipeBox.gameObject.SetActive(hasEntries);

        if (!hasEntries || recipeBox == null || recipeEntryPrefab == null)
            return;

        for (int i = 0; i < entries.Count; i++)
        {
            RecipeEntry entry = entries[i];
            RecipeRowView row = Instantiate(recipeEntryPrefab, recipeBox).GetComponent<RecipeRowView>();
            if (row == null)
                continue;

            RectTransform rect = row.GetComponent<RectTransform>();
            if (rect == null)
                continue;

            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(225f, -i * 32f);

            row.SetIngredient(entry.Ingredient);
            row.OnRemoved += RemoveIngredient;

            currentIngredientRows.Add(row);
        }
    }

    public void CloseScreen() => mixingScreen.SetActive(false);

    public void OpenScreen() => mixingScreen.SetActive(true);

    public void ClientAppear(Sprite sprite) => clientView.Appear(sprite);

    public void ClientDisappear() => clientView.Disappear();

    public void SetClientFace(Sprite sprite) => clientView.SetFace(sprite);

    public void Clear()
    {
        ClearIngredients();
        ClearRecipe();
        flaskLiquid.Clear();
    }
    
    public void SetMoney(int amount)
    {
        amount = Mathf.Max(0, amount);

        if (moneyText == null)
            return;

        if (!moneyInitialized)
        {
            moneyInitialized = true;
            displayedMoney = amount;
            moneyText.text = displayedMoney.ToString();
            return;
        }

        if (displayedMoney == amount)
            return;

        if (moneyRoutine != null)
            StopCoroutine(moneyRoutine);

        moneyRoutine = StartCoroutine(AnimateMoney(amount));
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
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = Mathf.SmoothStep(0f, 1f, t);

            displayedMoney = Mathf.RoundToInt(Mathf.Lerp(start, target, t));
            moneyText.text = displayedMoney.ToString();
            yield return null;
        }

        displayedMoney = target;
        moneyText.text = displayedMoney.ToString();
        moneyRoutine = null;
    }

    IEnumerator AnimatePayout(int target)
    {
        int start = displayedPayout;
        float duration = Mathf.Max(0.01f, moneyAnimationDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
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

            view.IngredientClicked -= IngredientClicked;
            view.IngredientPointed -= SetIngredientInfo;
            view.IngredientUnpointed -= CloseIngredientInfo;
            Destroy(view.gameObject);
        }

        currentIngredientViews = null;
        CloseIngredientInfoImmediate();
    }

    void RemoveIngredient(Ingredient ingredient, RecipeRowView row)
    {
        IngredientRemoved?.Invoke(ingredient);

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
    
    void SetIngredientInfo(IngredientViewData ingredient)
    {
        if (ingredient == null || ingredient.Ingredient == null) return;
        if (ingredientInfoScreen == null || idText == null || ingredientImage == null) return;

        idText.text = ingredient.Ingredient.Id;
        ingredientImage.sprite = ingredient.Sprite;
        descriptionText.text = ingredient.Ingredient.Description ?? string.Empty;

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
        {
            ingredientInfoScreen.SetActive(true);
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }
        else
        {
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }

        float start = canvasGroup.alpha;
        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, fadeDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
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
}
