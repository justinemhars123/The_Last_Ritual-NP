using UnityEngine;
using System.Collections.Generic;

public class RitualItemTracker : MonoBehaviour
{
    public static RitualItemTracker Instance { get; private set; }

    private HashSet<string> collectedRitualItems = new HashSet<string>();
    private bool ritualUnlocked = false;

    // Required items for ritual
    private static readonly string[] REQUIRED_ITEMS = { "Salt", "Herb", "Blood Moon Totem", "Blood Chalice" };

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        // Subscribe to inventory changes
        PlayerInventory.Instance.InventoryChanged += OnInventoryChanged;
    }

    private void OnInventoryChanged(IReadOnlyList<PlayerInventory.InventoryEntry> inventory)
    {
        // Check which ritual items are in inventory
        foreach (var entry in inventory)
        {
            if (entry.quantity > 0)
            {
                foreach (string requiredItem in REQUIRED_ITEMS)
                {
                    if (entry.itemName == requiredItem)
                    {
                        collectedRitualItems.Add(requiredItem);
                    }
                }
            }
        }

        // Check if all items collected
        if (collectedRitualItems.Count == REQUIRED_ITEMS.Length && !ritualUnlocked)
        {
            ritualUnlocked = true;
            OnRitualUnlocked();
            Debug.Log("RitualItemTracker: All ritual items collected! Ritual unlocked!");
        }
    }

    private void OnRitualUnlocked()
    {
        // Notify GameManager or other systems that ritual is unlocked
        // Can add event or other logic here
    }

    public bool IsRitualUnlocked()
    {
        return ritualUnlocked;
    }

    public bool HasAllItems()
    {
        return collectedRitualItems.Count == REQUIRED_ITEMS.Length;
    }

    public HashSet<string> GetCollectedItems()
    {
        return new HashSet<string>(collectedRitualItems);
    }

    private void OnDestroy()
    {
        if (PlayerInventory.Instance != null)
        {
            PlayerInventory.Instance.InventoryChanged -= OnInventoryChanged;
        }
    }
}
