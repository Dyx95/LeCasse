using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Inventaire local du joueur (non synchronisé en réseau).</summary>
public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance { get; private set; }

    readonly List<string> items = new List<string>();

    public IReadOnlyList<string> Items => items;
    public event Action<string> OnItemAdded;
    public event Action<string> OnItemRemoved;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public bool Has(string itemId) => items.Contains(itemId);

    public void Add(string itemId)
    {
        if (string.IsNullOrEmpty(itemId) || Has(itemId)) return;
        items.Add(itemId);
        OnItemAdded?.Invoke(itemId);
    }

    public bool Remove(string itemId)
    {
        if (!items.Remove(itemId)) return false;
        OnItemRemoved?.Invoke(itemId);
        return true;
    }
}
