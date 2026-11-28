using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ClientQueue", menuName = "Scriptable Objects/ClientQueueSO")]
public class ClientQueueSO : ScriptableObject
{
    public ClientSO[] Clients;

    void OnValidate()
    {
        if (Clients == null) return;

        var ids = new HashSet<string>();
        for (int i = 0; i < Clients.Length; i++)
        {
            ClientSO client = Clients[i];
            if (client == null)
            {
                Debug.LogWarning($"{name}: Clients[{i}] is empty.", this);
                continue;
            }

            if (string.IsNullOrWhiteSpace(client.ClientId))
                Debug.LogWarning($"{name}: Client '{client.name}' has empty ClientId.", this);
            else if (!ids.Add(client.ClientId.Trim()))
                Debug.LogWarning($"{name}: Duplicate ClientId '{client.ClientId}'.", this);
        }
    }
}
