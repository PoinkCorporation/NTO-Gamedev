public interface IClientProfileProvider
{
    ClientProfile GetProfile(int clientIndex);
}

public sealed class ClientProfile
{
    public bool HasIntro { get; }
    public bool HasResult { get; }
    public ClientFaceSpriteVM Sprites { get; }

    public ClientProfile(bool hasIntro, bool hasResult, ClientFaceSpriteVM sprites = default)
    {
        HasIntro = hasIntro;
        HasResult = hasResult;
        Sprites = sprites;
    }
}
