using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class MixingManager : MonoBehaviour
{
    [Header("Dependencies")]
    [SerializeField] MixingView viewComponent;
    [SerializeField] ScentDatabaseSO databaseAsset;
    [SerializeField] ClientQueueSO clientQueue;
    [SerializeField] ClientSO[] clients;
    [SerializeField] FamilyDisplayConfigSO familyDisplay;

    [Header("Dialogue")]
    [SerializeField] DialogueManager dialogue;

    [Header("Audio")]
    [SerializeField] SfxPlayer sfxPlayer;

    MixingSession session;
    DialogueGatewayAdapter dialogueGateway;

    IMixingView View => viewComponent;

    void Awake()
    {
        if (viewComponent == null)
        {
            Debug.LogError("MixingManager requires a MixingView.", this);
            enabled = false;
            return;
        }

        if (databaseAsset == null)
        {
            View.ShowValidation("Ошибка конфигурации: не назначена база ароматов.");
            Debug.LogError("MixingManager requires a ScentDatabaseSO.", this);
            enabled = false;
            return;
        }

        var report = new DataValidationReport();
        if (!databaseAsset.TryBuild(report, out ScentDatabase database, out List<IngredientSO> validIngredientSources))
        {
            View.ShowValidation("Ошибка конфигурации базы ароматов. Проверьте ScriptableObject.");
            Debug.LogError(report.Summary(), this);
            enabled = false;
            return;
        }

        var ingredientMap = BuildIngredientMap(database, validIngredientSources, report);
        var requests = new List<ClientRequest>();
        var validClients = new List<ClientSO>();
        BuildClients(report, requests, validClients);

        if (report.Issues.Count > 0)
        {
            Debug.LogWarning(report.Summary(), this);
            if (report.HasErrors)
            {
                View.ShowValidation("Конфигурация содержит ошибки. Проверьте ScriptableObject.");
                enabled = false;
                return;
            }

            View.ShowValidation("Некоторые данные пропущены из-за ошибок конфигурации. Проверьте консоль.");
        }

        if (requests.Count == 0 || validClients.Count == 0)
        {
            View.ShowValidation("Ошибка конфигурации: нет валидных клиентов.");
            enabled = false;
            return;
        }

        if (ingredientMap.Cards.Count == 0)
        {
            View.ShowValidation("Ошибка конфигурации: нет валидных ингредиентов.");
            enabled = false;
            return;
        }

        ClientSO[] clientArray = validClients.ToArray();
        ApplyClientFaceSprites(clientArray);

        dialogueGateway = new DialogueGatewayAdapter(dialogue, clientArray);
        var sfxGateway = new SfxGatewayAdapter(sfxPlayer);
        var validator = new RecipeValidator();
        var evaluator = new ScentEvaluator(database);
        var order = new OrderFlow(requests);
        var wallet = new Wallet();
        var familyNames = new FamilyNameProviderAdapter(familyDisplay);
        var clientProfiles = new ClientProfileProvider(clientArray);

        session = new MixingSession(
            View,
            dialogueGateway,
            sfxGateway,
            ingredientMap,
            clientProfiles,
            familyNames,
            validator,
            evaluator,
            order,
            wallet);
    }

    void Start()
    {
        session?.Start();
    }

    void OnDestroy()
    {
        session?.Dispose();
        dialogueGateway?.Dispose();
    }

    IngredientCatalogAdapter BuildIngredientMap(ScentDatabase database, List<IngredientSO> validSources, DataValidationReport report)
    {
        var domainIngredients = new List<Ingredient>();
        int count = Math.Min(database.Ingredients.Count, validSources != null ? validSources.Count : 0);
        for (int i = 0; i < count; i++)
        {
            IngredientSO source = validSources[i];
            Ingredient domain = database.Ingredients[i];
            if (source == null || domain == null)
                continue;

            if (source.Icon == null)
                report.AddWarning(source.name, "Icon", "Ingredient icon is missing.");

            domainIngredients.Add(domain);
        }

        viewComponent.SetIngredientVisuals(validSources, domainIngredients);
        return new IngredientCatalogAdapter(domainIngredients);
    }

    void BuildClients(DataValidationReport report, List<ClientRequest> requests, List<ClientSO> validClients)
    {
        ClientSO[] sourceClients = ResolveClients(report);
        if (sourceClients == null)
        {
            report.AddError(name, "Clients", "Client list is empty.");
            return;
        }

        for (int i = 0; i < sourceClients.Length; i++)
        {
            ClientSO client = sourceClients[i];
            if (client == null)
            {
                report.AddWarning(name, $"Clients[{i}]", "Empty client slot skipped.");
                continue;
            }

            var clientReport = new DataValidationReport();
            if (!client.TryToDomain(clientReport, out ClientRequest request))
            {
                report.AddRange(clientReport);
                report.AddWarning(client.name, "Client", "Client skipped due to invalid configuration.");
                continue;
            }

            report.AddRange(clientReport);
            requests.Add(request);
            validClients.Add(client);
        }
    }

    ClientSO[] ResolveClients(DataValidationReport report)
    {
        bool hasQueue = clientQueue != null && clientQueue.Clients != null && clientQueue.Clients.Length > 0;
        bool hasLegacy = clients != null && clients.Length > 0;

        if (hasQueue)
        {
            if (hasLegacy)
                report.AddWarning(name, "Clients", "ClientQueueSO is used; legacy clients array is ignored.");
            return clientQueue.Clients;
        }

        if (clientQueue != null)
            report.AddWarning(name, "ClientQueue", "ClientQueueSO is empty, legacy clients array is used.");

        return clients;
    }

    void ApplyClientFaceSprites(ClientSO[] clientArray)
    {
        ClientSO first = clientArray != null && clientArray.Length > 0 ? clientArray[0] : null;
        if (first == null)
        {
            viewComponent.SetClientFaceSprites(null, null, null);
            return;
        }

        viewComponent.SetClientFaceSprites(first.SilentSprite, first.AngrySprite, first.TalkingSprite);
    }
}
