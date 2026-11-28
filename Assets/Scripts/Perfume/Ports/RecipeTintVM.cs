public readonly struct RecipeTintVM
{
    public bool HasValue { get; }
    public float R { get; }
    public float G { get; }
    public float B { get; }

    public RecipeTintVM(float r, float g, float b)
    {
        HasValue = true;
        R = r;
        G = g;
        B = b;
    }

    public static RecipeTintVM Empty => default;
}
