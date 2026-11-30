using System;
using UnityEngine;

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
            profiles[i] = new ClientProfile(hasIntro, hasResult, BuildSpriteKeys(i, client));
        }
    }

    public ClientProfile GetProfile(int clientIndex)
    {
        if (clientIndex < 0 || clientIndex >= profiles.Length)
            return new ClientProfile(false, false, ClientFaceSpriteVM.Empty);

        return profiles[clientIndex] ?? new ClientProfile(false, false, ClientFaceSpriteVM.Empty);
    }

    static ClientFaceSpriteVM BuildSpriteKeys(int clientIndex, ClientSO client)
    {
        if (client == null)
            return ClientFaceSpriteVM.Empty;

        return new ClientFaceSpriteVM(
            SpriteKey(clientIndex, "silent", client.SilentSprite),
            SpriteKey(clientIndex, "angry", client.AngrySprite),
            SpriteKey(clientIndex, "talking", client.TalkingSprite),
            SpriteKey(clientIndex, "happy", client.HappySprite));
    }

    static string SpriteKey(int clientIndex, string face, Sprite sprite)
    {
        return sprite != null ? ClientFaceSpriteVM.BuildKey(clientIndex, face) : string.Empty;
    }
}
