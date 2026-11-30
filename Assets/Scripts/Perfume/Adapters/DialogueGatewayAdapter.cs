using System;

public sealed class DialogueGatewayAdapter : IDialogueGateway
{
    readonly DialogueManager dialogue;
    readonly ClientSO[] clientSources;

    public DialogueGatewayAdapter(DialogueManager dialogue, ClientSO[] clientSources)
    {
        this.dialogue = dialogue;
        this.clientSources = clientSources ?? Array.Empty<ClientSO>();
        if (dialogue != null)
            dialogue.FaceChanged += OnFaceChanged;
    }

    public event Action<ClientFace> FaceChanged;
    public bool IsRunning => dialogue != null && dialogue.IsRunning;

    public void Dispose()
    {
        if (dialogue != null)
            dialogue.FaceChanged -= OnFaceChanged;
    }

    public void SetClientVariables(ClientRequest client, IFamilyNameProvider familyNames)
    {
        if (dialogue == null || client == null) return;

        dialogue.SetVariable("client_id", client.ClientId);
        dialogue.SetVariable("desired_notes", client.Desired.ToString());
        dialogue.SetVariable("avoided_families", JoinFamilies(client.AvoidedFamilies, familyNames));
        dialogue.SetVariable("liked_families", JoinFamilies(client.LikedFamilies, familyNames));
        dialogue.SetVariable("base_fee", client.BaseFee);
        dialogue.SetVariable("min_stars", client.MinStars);
    }

    public void SetResultVariables(EvaluationResult result, IFamilyNameProvider familyNames)
    {
        if (dialogue == null || result == null) return;

        dialogue.SetVariable("result_stars", result.Stars);
        dialogue.SetVariable("result_score", result.Score);
        dialogue.SetVariable("result_feedback", JoinFamilies(result.FeedbackKeys, familyNames));
    }

    public void EnterIntro(int clientIndex, Action onFinished)
    {
        ClientSO client = GetClient(clientIndex);
        if (dialogue == null || client == null || client.IntroInk == null)
        {
            onFinished?.Invoke();
            return;
        }

        dialogue.EnterDialogueMode(client.IntroInk, onFinished);
    }

    public void EnterResult(int clientIndex, Action onFinished)
    {
        ClientSO client = GetClient(clientIndex);
        if (dialogue == null || client == null || client.ResultInk == null)
        {
            onFinished?.Invoke();
            return;
        }

        dialogue.EnterDialogueMode(client.ResultInk, onFinished);
    }

    void OnFaceChanged(string faceId)
    {
        if (string.IsNullOrWhiteSpace(faceId))
        {
            FaceChanged?.Invoke(ClientFace.None);
            return;
        }

        switch (faceId.Trim().ToLowerInvariant())
        {
            case "silent": FaceChanged?.Invoke(ClientFace.Silent); break;
            case "angry": FaceChanged?.Invoke(ClientFace.Angry); break;
            case "talking": FaceChanged?.Invoke(ClientFace.Talking); break;
            case "happy": FaceChanged?.Invoke(ClientFace.Happy); break;
            default: FaceChanged?.Invoke(ClientFace.Silent); break;
        }
    }

    ClientSO GetClient(int clientIndex)
    {
        if (clientIndex < 0 || clientIndex >= clientSources.Length)
            return null;
        return clientSources[clientIndex];
    }

    static string JoinFamilies(System.Collections.Generic.IReadOnlyCollection<ScentFamily> families, IFamilyNameProvider familyNames)
    {
        if (familyNames != null)
            return familyNames.Join(families);

        if (families == null || families.Count == 0)
            return "нет";

        return string.Join(", ", families);
    }
}
