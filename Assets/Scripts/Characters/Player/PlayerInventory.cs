using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The player's items and money. Every scene has its own PlayerInventory, but what you carry goes with
/// you: the first one of a play session starts with what is set in its inspector, later ones take over
/// whatever the previous scene had.
/// </summary>
public class PlayerInventory : MonoBehaviour
{
    public static PlayerInventory Current
    {
        get
        {
            if (instance == null)
            {
                instance = FindAnyObjectByType<PlayerInventory>();
            }
            return instance;
        }
    }
    private static PlayerInventory instance;

    [Tooltip("What the player starts with, only used in the first scene of a play session.")]
    [SerializeField] private List<Item> inventoryItems = new List<Item>();
    [Header("Money on hand ($)")]
    [SerializeField] private int money = 0;
    private const int MAX_INVENTORY_SIZE = 10;

    // What the player carries between scenes.
    private static readonly List<Item> carriedItems = new List<Item>();
    private static int carriedMoney = 0;
    private static bool isCarrying = false;

    // Static Events
    public delegate void OnInventoryChanged();
    public static event OnInventoryChanged onInventoryChanged;

    public IReadOnlyList<Item> Items => inventoryItems;
    public int Money => money;
    public bool IsFull => inventoryItems.Count >= MAX_INVENTORY_SIZE;

    // Start is called before the first frame update
    void Awake()
    {
        if (isCarrying)
        {
            inventoryItems = new List<Item>(carriedItems);
            money = carriedMoney;
        }
        inventoryItems.Capacity = Mathf.Max(MAX_INVENTORY_SIZE, inventoryItems.Count);
        Carry(inventoryItems, money);
    }

    // Start every play session with the inspector values (also when domain reload is disabled).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetAll()
    {
        carriedItems.Clear();
        carriedMoney = 0;
        isCarrying = false;
    }

    /// <summary>
    /// Replace what the player carries, e.g. when loading a saved game. Also works before a scene with
    /// a PlayerInventory is loaded.
    /// </summary>
    public static void Restore(IEnumerable<Item> a_items, int a_money)
    {
        List<Item> items = new List<Item>();
        foreach (Item item in a_items)
        {
            if (item != null)
            {
                items.Add(item);
            }
        }
        Carry(items, a_money);

        if (instance == null)
        {
            instance = FindAnyObjectByType<PlayerInventory>();
        }
        if (instance != null)
        {
            instance.inventoryItems = new List<Item>(carriedItems);
            instance.money = carriedMoney;
        }
        onInventoryChanged?.Invoke();
    }

    /// <summary>
    /// What the player carries right now, also between scenes.
    /// </summary>
    public static IReadOnlyList<Item> CarriedItems => carriedItems;
    public static int CarriedMoney => carriedMoney;

    private static void Carry(List<Item> a_items, int a_money)
    {
        if (!ReferenceEquals(a_items, carriedItems))
        {
            carriedItems.Clear();
            carriedItems.AddRange(a_items);
        }
        carriedMoney = Mathf.Max(0, a_money);
        isCarrying = true;
    }

    private void Changed()
    {
        Carry(inventoryItems, money);
        onInventoryChanged?.Invoke();
    }

    public void AddToInventory(Item a_item)
    {
        TryAddItem(a_item);
    }

    /// <summary>
    /// Add an item, returns false when the inventory is full.
    /// </summary>
    public bool TryAddItem(Item a_item)
    {
        if (a_item == null)
        {
            return false;
        }

        if (IsFull)
        {
            Debug.Log("Inventory is full!");
            return false;
        }

        inventoryItems.Add(a_item);
        Debug.Log("Added Item: " + a_item.DisplayName);
        Changed();
        return true;
    }

    /// <summary>
    /// Remove up to a_amount of an item, returns how many were removed.
    /// </summary>
    public int RemoveFromInventory(Item a_item, int a_amount = 1)
    {
        int removed = 0;
        while (removed < a_amount && inventoryItems.Remove(a_item))
        {
            removed++;
        }

        if (removed > 0)
        {
            Changed();
        }
        return removed;
    }

    public int CountItem(Item a_item)
    {
        if (a_item == null)
        {
            return 0;
        }

        int count = 0;
        foreach (Item item in inventoryItems)
        {
            if (item == a_item)
            {
                count++;
            }
        }
        return count;
    }

    public bool HasItem(Item a_item, int a_amount = 1)
    {
        return CountItem(a_item) >= a_amount;
    }

    public void AddMoney(int a_amount)
    {
        if (a_amount == 0)
        {
            return;
        }

        money = Mathf.Max(0, money + a_amount);
        Changed();
    }

    /// <summary>
    /// Pay money, returns false (and pays nothing) when there isn't enough.
    /// </summary>
    public bool SpendMoney(int a_amount)
    {
        if (money < a_amount)
        {
            return false;
        }

        AddMoney(-a_amount);
        return true;
    }
}
