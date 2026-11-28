using System;

public sealed class ClientProfileProvider : IClientProfileProvider
{
    readonly ClientProfile[] profiles;

    public ClientProfileProvider(ClientSO[] clients)
    {
        clients ??= Array.Empty<ClientSO>();
        profiles = new ClientProfile[clients.Length];
        for (int i = 0; i < clients.Length; i++)
        {
            ClientSO client = clients[i];
            bool hasIntro = client != null && client.IntroInk != null;
            bool hasResult = client != null && client.ResultInk != null;
            profiles[i] = new ClientProfile(hasIntro, hasResult);
        }
    }

    public ClientProfile GetProfile(int clientIndex)
    {
        if (clientIndex < 0 || clientIndex >= profiles.Length)
            return new ClientProfile(false, false);

        return profiles[clientIndex] ?? new ClientProfile(false, false);
    }
}
