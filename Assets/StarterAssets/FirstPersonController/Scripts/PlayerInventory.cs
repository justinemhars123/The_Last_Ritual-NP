using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    [Serializable]
    public class InventoryEntry
    {
        public string itemName;
        public int quantity;
    }

    private static PlayerInventory instance;
    private static bool isQuitting = false;

    public static PlayerInventory Instance
    {
        get
        {
            if (isQuitting || !Application.isPlaying)
            {
                return null;
            }

            if (instance == null)
            {
                instance = FindObjectOfType<PlayerInventory>();

                if (instance == null)
                {
                    GameObject inventoryObject = new GameObject("PlayerInventory");
                    instance = inventoryObject.AddComponent<PlayerInventory>();
                }
            }

            return instance;
        }
    }

    public event Action<IReadOnlyList<InventoryEntry>> InventoryChanged;

    [SerializeField] private List<InventoryEntry> collectedItems = new List<InventoryEntry>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void BootstrapInventory()
    {
        PlayerInventory inventory = Instance;
        InventoryUI.EnsureCreated(inventory);
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        InventoryUI.EnsureCreated(this);
    }

    private void OnApplicationQuit()
    {
        isQuitting = true;
    }

    public void AddItem(string itemName, int amount = 1)
    {
        if (string.IsNullOrWhiteSpace(itemName) || amount <= 0)
        {
            return;
        }

        InventoryEntry existingEntry = collectedItems.Find(entry => entry.itemName == itemName);

        if (existingEntry != null)
        {
            existingEntry.quantity += amount;
        }
        else
        {
            collectedItems.Add(new InventoryEntry
            {
                itemName = itemName,
                quantity = amount
            });
        }

        InventoryChanged?.Invoke(collectedItems);
    }

    public IReadOnlyList<InventoryEntry> GetCollectedItems()
    {
        return collectedItems;
    }

    public bool HasItem(string itemName, int minimumQuantity = 1)
    {
        if (string.IsNullOrWhiteSpace(itemName) || minimumQuantity <= 0)
        {
            return false;
        }

        InventoryEntry entry = collectedItems.Find(existingEntry =>
            string.Equals(existingEntry.itemName, itemName, StringComparison.OrdinalIgnoreCase));

        return entry != null && entry.quantity >= minimumQuantity;
    }
}
