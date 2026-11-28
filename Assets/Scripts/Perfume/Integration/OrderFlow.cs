using System;
using System.Collections.Generic;

public sealed class OrderFlow
{
    readonly IReadOnlyList<ClientRequest> clients;
    int index = -1;

    public OrderFlow(IEnumerable<ClientRequest> clients)
    {
        if (clients == null)
            throw new ArgumentNullException(nameof(clients));

        var copy = new List<ClientRequest>();
        foreach (ClientRequest client in clients)
        {
            if (client == null)
                throw new ArgumentException("Client list contains a null entry.", nameof(clients));

            copy.Add(client);
        }

        this.clients = copy.AsReadOnly();
    }

    public int Count => clients.Count;
    public int Index => index;

    public bool HasCurrent => index >= 0 && index < clients.Count;
    public bool HasNext => index + 1 < clients.Count;

    public ClientRequest Current => HasCurrent ? clients[index] : null;

    public bool MoveNext()
    {
        if (!HasNext)
            return false;

        index++;
        return true;
    }

    public bool TryMoveNext(out ClientRequest client)
    {
        if (!MoveNext())
        {
            client = null;
            return false;
        }

        client = Current;
        return true;
    }

    public void Reset()
    {
        index = -1;
    }
}
