using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;

public abstract class ObjectWithOutline : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [FormerlySerializedAs("iconGraphic")]
    [SerializeField] Graphic outlineGraphic;

    [SerializeField] float hoverWidth = 2f;
    [SerializeField] float speed = 12f;
    [SerializeField] Color hoverColor = new Color(1f, 0.8f, 0.2f, 1f);
    [SerializeField, Range(0f, 1f)] float alphaClickThreshold = 0.5f;

    static readonly int OnId = Shader.PropertyToID("_OutlineOn");
    static readonly int WidthId = Shader.PropertyToID("_OutlineWidth");
    static readonly int HoverColorId = Shader.PropertyToID("_HoverColor");
    static readonly int TexelSizeId = Shader.PropertyToID("_MainTex_TexelSize");

    Material material;
    Vector4 texelSize = new Vector4(1f / 256f, 1f / 256f, 256f, 256f);
    float onTarget;
    float on;

    protected Graphic OutlineGraphic => outlineGraphic;

    protected virtual void Awake()
    {
        if (outlineGraphic == null)
            outlineGraphic = GetComponent<Graphic>();

        if (outlineGraphic == null)
            return;

        outlineGraphic.raycastTarget = true;
        RefreshAlphaHitTest();

        Material sourceMaterial = outlineGraphic.material;
        if (sourceMaterial != null)
        {
            material = new Material(sourceMaterial);
            outlineGraphic.material = material;
        }

        RefreshOutlineTexelSize();
        ApplyOutlineProperties();
    }

    protected virtual void Update()
    {
        on = Mathf.MoveTowards(on, onTarget, speed * Time.deltaTime);
        ApplyOutlineProperties();
    }

    public virtual void OnPointerEnter(PointerEventData eventData) => onTarget = 1f;

    public virtual void OnPointerExit(PointerEventData eventData) => onTarget = 0f;

    public virtual void SetHighlighted(bool highlighted) => onTarget = highlighted ? 1f : 0f;

    protected void PrepareForSpriteChange()
    {
        if (outlineGraphic is Image image)
            image.alphaHitTestMinimumThreshold = 0f;
    }

    protected void RefreshAlphaHitTest()
    {
        if (!(outlineGraphic is Image image))
            return;

        Texture2D texture = image.sprite != null ? image.sprite.texture : null;
        image.alphaHitTestMinimumThreshold = texture != null && texture.isReadable
            ? alphaClickThreshold
            : 0f;
    }

    protected void RefreshOutlineTexelSize()
    {
        Texture texture = outlineGraphic != null ? outlineGraphic.mainTexture : null;
        if (texture == null)
            return;

        float width = Mathf.Max(1f, texture.width);
        float height = Mathf.Max(1f, texture.height);
        texelSize = new Vector4(1f / width, 1f / height, width, height);
    }

    protected void ApplyOutlineProperties()
    {
        if (material == null)
            return;

        material.SetFloat(OnId, on);
        material.SetFloat(WidthId, hoverWidth);
        material.SetColor(HoverColorId, hoverColor);
        material.SetVector(TexelSizeId, texelSize);
    }
}
