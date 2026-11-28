using System;
using UnityEngine;

public sealed class Wallet
{
    public int Balance { get; private set; }

    public Wallet(int startingBalance = 0)
    {
        if (startingBalance < 0)
            throw new ArgumentOutOfRangeException(nameof(startingBalance));

        Balance = startingBalance;
    }

    public void Add(int amount)
    {
        if (amount < 0)
            throw new ArgumentOutOfRangeException(nameof(amount));

        Balance += amount;
    }
}
