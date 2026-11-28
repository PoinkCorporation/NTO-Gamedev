public interface IClientProfileProvider
{
    ClientProfile GetProfile(int clientIndex);
}

public sealed class ClientProfile
{
    public bool HasIntro { get; }
    public bool HasResult { get; }

    public ClientProfile(bool hasIntro, bool hasResult)
    {
        HasIntro = hasIntro;
        HasResult = hasResult;
    }
}
