using System;
using Ink.UnityIntegration;
using UnityEngine;

[CreateAssetMenu(fileName = "Client", menuName = "Scriptable Objects/ClientSO")]
public class ClientSO : ScriptableObject
{
    public string ClientId;
    public ScentProfileSO Desired;
    public ScentFamily[] AvoidedFamilies;
    public ScentFamily[] LikedFamilies;

    [Min(0)] public int BaseFee;
    [Range(0, 3)] public int MinStars;

    [Min(1)] public int MaxIngredients = 6;
    [Range(1, 5)] public int MinDrops = 1;
    [Range(1, 5)] public int MaxDrops = 5;
    [Min(1)] public int DropBudget = 9;

    [Header("Dialogue")]
    public InkFile IntroInk;
    public InkFile ResultInk;

    [Header("Sprites")]
    public Sprite SilentSprite;
    public Sprite AngrySprite;
    public Sprite TalkingSprite;
    

    public ClientRequest ToDomain()
    {
        if (Desired == null)
            throw new InvalidOperationException($"Client '{name}' has no desired profile assigned.");

        var limits = new RecipeLimits(
            MaxIngredients,
            MinDrops,
            MaxDrops,
            DropBudget);

        return new ClientRequest(
            ClientId,
            Desired.ToDomain(),
            limits,
            AvoidedFamilies,
            LikedFamilies,
            BaseFee,
            MinStars);
    }
}
