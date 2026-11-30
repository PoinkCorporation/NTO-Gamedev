using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class ClientView : ObjectWithOutline, IPointerClickHandler
{
    public event Action Clicked;
    [SerializeField] float fadeDuration = 0.25f;
    CanvasGroup canvasGroup;
    Coroutine fadeRoutine;
    Image image;

    protected override void Awake()
    {
        base.Awake();

        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        if (image == null)
            image = GetComponent<Image>();
    }

    public void OnPointerClick(PointerEventData e)
    {
        Clicked?.Invoke();
    }

    public void Appear(Sprite sprite)
    {
        if (canvasGroup != null && canvasGroup.alpha > 0.01f)
        {
            StartFadeTransition(sprite);
            return;
        }

        SetSprite(sprite);
        StartFade(1f, true);
    }

    public void Disappear() => StartFade(0f, false);

    public void SetFace(Sprite sprite)
    {
        if (sprite == null) return;
        SetSprite(sprite);
    }

    void SetSprite(Sprite sprite)
    {
        if (image == null) image = GetComponent<Image>();
        PrepareForSpriteChange();
        image.sprite = sprite;
        RefreshAlphaHitTest();
        RefreshOutlineTexelSize();
        ApplyOutlineProperties();
    }

    void StartFade(float target, bool visible)
    {
        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);

        fadeRoutine = StartCoroutine(FadeRoutine(target, visible, true));
    }

    void StartFadeTransition(Sprite sprite)
    {
        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);

        fadeRoutine = StartCoroutine(FadeTransition(sprite));
    }

    IEnumerator FadeTransition(Sprite sprite)
    {
        if (canvasGroup.alpha > 0.01f)
            yield return FadeRoutine(0f, false, false);

        SetSprite(sprite);
        yield return FadeRoutine(1f, true, false);
        fadeRoutine = null;
    }

    IEnumerator FadeRoutine(float target, bool visible, bool clearRoutine)
    {
        if (!visible)
        {
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }

        float start = canvasGroup.alpha;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            canvasGroup.alpha = Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }

        canvasGroup.alpha = target;
        canvasGroup.blocksRaycasts = visible;
        canvasGroup.interactable = visible;
        if (clearRoutine)
            fadeRoutine = null;
    }
}
