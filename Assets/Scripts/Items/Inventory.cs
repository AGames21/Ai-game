using System;
using System.Collections.Generic;

public class Inventory
{
    readonly Dictionary<ItemId, int> counts = new Dictionary<ItemId, int>();

    public event Action Changed;

    public int Count(ItemId id)
    {
        return counts.TryGetValue(id, out var c) ? c : 0;
    }

    public void Add(ItemId id, int amount = 1)
    {
        if (id == ItemId.None || amount <= 0) return;
        counts[id] = Count(id) + amount;
        Changed?.Invoke();
    }

    public bool Remove(ItemId id, int amount = 1)
    {
        if (Count(id) < amount) return false;
        counts[id] -= amount;
        if (counts[id] <= 0) counts.Remove(id);
        Changed?.Invoke();
        return true;
    }

    public bool Has(ItemId id, int amount = 1)
    {
        return Count(id) >= amount;
    }

    public IEnumerable<KeyValuePair<ItemId, int>> All()
    {
        return counts;
    }
}
