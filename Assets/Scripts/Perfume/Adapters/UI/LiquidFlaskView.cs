using UnityEngine;
using UnityEngine.UI;

public sealed class LiquidFlaskView : MonoBehaviour
{
    [SerializeField] Graphic liquidGraphic;
    [SerializeField] Sprite liquidMaskSprite;

    [SerializeField] float fillSpeed = 6f;
    [SerializeField] float colorSpeed = 6f;
    [SerializeField] float baseWaveAmplitude = 0.006f;
    [SerializeField] float waveImpulse = 0.008f;
    [SerializeField] float waveAttack = 10f;
    [SerializeField] float waveDecay = 1.2f;

    static readonly int FillId = Shader.PropertyToID("_Fill");
    static readonly int WaveAmplitudeId = Shader.PropertyToID("_WaveAmplitude");
    static readonly int LiquidTopId = Shader.PropertyToID("_LiquidTop");
    static readonly int LiquidBottomId = Shader.PropertyToID("_LiquidBottom");
    static readonly int TextureSampleAddId = Shader.PropertyToID("_TextureSampleAdd");

    Material material;
    float currentFill;
    float targetFill;
    float wave;
    float waveTarget;

    Color currentTop, currentBottom;
    Color targetTop, targetBottom;

    void Awake()
    {
        if (liquidGraphic == null)
            liquidGraphic = GetComponent<Graphic>();

        if (liquidGraphic == null)
            return;

        liquidGraphic.raycastTarget = false;
        AssignMaskSprite();

        Material sourceMaterial = liquidGraphic.material;
        if (sourceMaterial == null)
            return;

        material = new Material(sourceMaterial);
        liquidGraphic.material = material;
        material.SetColor(TextureSampleAddId, new Color(1f, 1f, 1f, 0f));

        float materialWaveAmplitude = material.GetFloat(WaveAmplitudeId);
        if (materialWaveAmplitude > 0f)
            baseWaveAmplitude = materialWaveAmplitude;

        currentFill = material.GetFloat(FillId);
        targetFill = currentFill;
        currentTop = targetTop = material.GetColor(LiquidTopId);
        currentBottom = targetBottom = material.GetColor(LiquidBottomId);
        wave = 0f;
        waveTarget = 0f;
    }

    void AssignMaskSprite()
    {
        if (!(liquidGraphic is Image image) || image.sprite != null)
            return;

        Sprite mask = liquidMaskSprite;
        if (mask == null && transform.parent != null)
        {
            Transform bottle = transform.parent.Find("FlaskImage");
            Image bottleImage = bottle != null ? bottle.GetComponent<Image>() : null;
            if (bottleImage != null)
                mask = bottleImage.sprite;
        }

        if (mask != null)
            image.sprite = mask;
    }

    void Update()
    {
        if (material == null)
            return;

        float nextFill = Mathf.Lerp(currentFill, targetFill, 1f - Mathf.Exp(-fillSpeed * Time.deltaTime));
        if (Mathf.Abs(targetFill - nextFill) < 0.001f)
            nextFill = targetFill;

        if (!Mathf.Approximately(nextFill, currentFill))
        {
            currentFill = nextFill;
            material.SetFloat(FillId, currentFill);
        }

        waveTarget *= Mathf.Exp(-waveDecay * Time.deltaTime);
        wave = Mathf.Lerp(wave, waveTarget, 1f - Mathf.Exp(-waveAttack * Time.deltaTime));
        material.SetFloat(WaveAmplitudeId, baseWaveAmplitude + wave);

        float colorT = 1f - Mathf.Exp(-colorSpeed * Time.deltaTime);
        currentTop = Color.Lerp(currentTop, targetTop, colorT);
        currentBottom = Color.Lerp(currentBottom, targetBottom, colorT);

        if (ColorsClose(currentTop, targetTop))
            currentTop = targetTop;

        if (ColorsClose(currentBottom, targetBottom))
            currentBottom = targetBottom;

        material.SetColor(LiquidTopId, currentTop);
        material.SetColor(LiquidBottomId, currentBottom);
    }

    public void SetDrops(int drops, int budget, IngredientTint tint)
    {
        int safeBudget = Mathf.Max(1, budget);
        SetFill((float)drops / safeBudget, tint);
        waveTarget = Mathf.Max(waveTarget, waveImpulse);
    }

    public void SetFill(float fill, IngredientTint tint)
    {
        targetFill = Mathf.Clamp01(fill);
        SetColor(tint);
    }

    public void Clear()
    {
        targetFill = 0f;
        targetTop = Color.white;
        targetBottom = Color.white;
        waveTarget = Mathf.Max(waveTarget, waveImpulse * 0.5f);
    }

    void SetColor(IngredientTint tint)
    {
        if (material == null)
            return;

        Color baseColor = tint == null
            ? Color.white
            : new Color(tint.R, tint.G, tint.B, 1f);

        Color top = new Color(
            Mathf.Clamp01(baseColor.r * 1.15f),
            Mathf.Clamp01(baseColor.g * 1.15f),
            Mathf.Clamp01(baseColor.b * 1.15f),
            1f);

        Color bottom = new Color(
            baseColor.r * 0.65f,
            baseColor.g * 0.65f,
            baseColor.b * 0.65f,
            1f);

        targetTop = top;
        targetBottom = bottom;
    }

    static bool ColorsClose(Color a, Color b)
    {
        return Mathf.Abs(a.r - b.r) < 0.001f
            && Mathf.Abs(a.g - b.g) < 0.001f
            && Mathf.Abs(a.b - b.b) < 0.001f
            && Mathf.Abs(a.a - b.a) < 0.001f;
    }
}
