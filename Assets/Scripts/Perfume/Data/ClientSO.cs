using System;
using System.Collections.Generic;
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
    public Sprite HappySprite;

    public bool TryToDomain(DataValidationReport report, out ClientRequest request)
    {
        report ??= new DataValidationReport();
        string source = name;

        if (string.IsNullOrWhiteSpace(ClientId))
            report.AddError(source, "ClientId", "Client id is required.");

        if (Desired == null)
        {
            report.AddError(source, "Desired", "Desired profile is required.");
        }
        else if (Desired.ToDomain().IsEmpty)
        {
            report.AddError(source, "Desired", "Desired profile must contain at least one valid weight.");
        }

        if (MinDrops > MaxDrops)
            report.AddError(source, "Limits", "MinDrops cannot be greater than MaxDrops.");

        long minBudget = MinDrops;
        long maxBudget = (long)Mathf.Max(1, MaxIngredients) * Mathf.Max(1, MaxDrops);
        if (DropBudget < minBudget || DropBudget > maxBudget)
            report.AddError(source, "DropBudget", $"DropBudget must be in range {minBudget}..{maxBudget}.");

        if (HasFamilyConflict(AvoidedFamilies, LikedFamilies))
            report.AddWarning(source, "Families", "Same family appears in avoided and liked; avoided takes precedence.");

        if (report.HasErrors)
        {
            request = null;
            return false;
        }

        try
        {
            var limits = new RecipeLimits(MaxIngredients, MinDrops, MaxDrops, DropBudget);
            request = new ClientRequest(
                ClientId,
                Desired.ToDomain(),
                limits,
                AvoidedFamilies,
                LikedFamilies,
                BaseFee,
                MinStars);
            return true;
        }
        catch (Exception ex)
        {
            report.AddError(source, "ToDomain", ex.Message);
            request = null;
            return false;
        }
    }

    public ClientRequest ToDomain()
    {
        DataValidationReport report = new DataValidationReport();
        if (TryToDomain(report, out ClientRequest request))
            return request;

        throw new InvalidOperationException(report.Summary());
    }

    void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(ClientId))
            Debug.LogWarning($"{name}: ClientId is empty.", this);
        if (Desired == null)
            Debug.LogWarning($"{name}: Desired profile is missing.", this);
        else if (Desired.ToDomain().IsEmpty)
            Debug.LogWarning($"{name}: Desired profile is empty or invalid.", this);
        if (IntroInk == null)
            Debug.LogWarning($"{name}: IntroInk is missing.", this);
        if (ResultInk == null)
            Debug.LogWarning($"{name}: ResultInk is missing.", this);
        if (SilentSprite == null)
            Debug.LogWarning($"{name}: SilentSprite is missing.", this);
        if (AngrySprite == null)
            Debug.LogWarning($"{name}: AngrySprite is missing; silent sprite will be used.", this);
        if (TalkingSprite == null)
            Debug.LogWarning($"{name}: TalkingSprite is missing; silent sprite will be used.", this);
        if (HappySprite == null)
            Debug.LogWarning($"{name}: HappySprite is missing; silent sprite will be used.", this);

        long minBudget = MinDrops;
        long maxBudget = (long)Mathf.Max(1, MaxIngredients) * Mathf.Max(1, MaxDrops);
        if (DropBudget < minBudget || DropBudget > maxBudget)
            Debug.LogWarning($"{name}: DropBudget {DropBudget} is outside {minBudget}..{maxBudget}.", this);

        WarnDuplicateFamilies(AvoidedFamilies, "AvoidedFamilies");
        WarnDuplicateFamilies(LikedFamilies, "LikedFamilies");
        if (HasFamilyConflict(AvoidedFamilies, LikedFamilies))
            Debug.LogWarning($"{name}: Same family appears in avoided and liked; avoided takes precedence.", this);
    }

    void WarnDuplicateFamilies(ScentFamily[] families, string field)
    {
        if (families == null) return;
        var seen = new HashSet<ScentFamily>();
        for (int i = 0; i < families.Length; i++)
        {
            if (!seen.Add(families[i]))
                Debug.LogWarning($"{name}: Duplicate {field} value {families[i]}.", this);
        }
    }

    static bool HasFamilyConflict(ScentFamily[] avoided, ScentFamily[] liked)
    {
        if (avoided == null || liked == null) return false;
        var seen = new HashSet<ScentFamily>();
        for (int i = 0; i < avoided.Length; i++) seen.Add(avoided[i]);
        for (int i = 0; i < liked.Length; i++)
            if (seen.Contains(liked[i])) return true;
        return false;
    }
}
