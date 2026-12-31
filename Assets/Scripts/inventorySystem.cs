using System;
using System.Collections.Generic;
using UnityEngine;

public class inventorySystem : MonoBehaviour
{
    private readonly Dictionary<itemData, int> inventory = new Dictionary<itemData, int>();
    public event Action onInventoryChanged;

    // Preserve the existing public API and itemData keys for the current UI.
    public Dictionary<itemData, int> getInventory() => inventory;

    public void addItem(itemData item, int quantity)
    {
        if (item == null || quantity <= 0) return;
        int current = getItemQuantity(item);
        if (current > int.MaxValue - quantity)
        {
            Debug.LogError("Inventory quantity overflow.");
            return;
        }
        inventory[item] = current + quantity;
        NotifyInventoryChanged();
    }

    public bool removeItem(itemData item, int quantity)
    {
        if (quantity <= 0 || item == null || getItemQuantity(item) < quantity) return false;
        RemoveWithoutNotification(item, quantity);
        NotifyInventoryChanged();
        return true;
    }

    public int getItemQuantity(itemData item)
    {
        return item != null && inventory.TryGetValue(item, out var quantity) ? quantity : 0;
    }

    private static bool TryAggregate(ingredientData[] ingredients, out Dictionary<itemData, int> costs)
    {
        costs = new Dictionary<itemData, int>();
        if (ingredients == null || ingredients.Length == 0) return false;
        foreach (var ingredient in ingredients)
        {
            if (ingredient == null || ingredient.item == null || ingredient.quantity <= 0) return false;
            costs.TryGetValue(ingredient.item, out int current);
            if (current > int.MaxValue - ingredient.quantity) return false;
            costs[ingredient.item] = current + ingredient.quantity;
        }
        return true;
    }

    public bool CanConsumeIngredients(ingredientData[] ingredients)
    {
        if (!TryAggregate(ingredients, out var costs)) return false;
        foreach (var cost in costs)
            if (getItemQuantity(cost.Key) < cost.Value) return false;
        return true;
    }

    // Atomic all-or-nothing consumption, including repeated references to the same item.
    public bool TryConsumeIngredients(ingredientData[] ingredients)
    {
        if (!TryAggregate(ingredients, out var costs)) return false;
        foreach (var cost in costs)
            if (getItemQuantity(cost.Key) < cost.Value) return false;
        foreach (var cost in costs) RemoveWithoutNotification(cost.Key, cost.Value);
        NotifyInventoryChanged();
        return true;
    }

    private void NotifyInventoryChanged()
    {
        // A broken UI listener must not roll back or interrupt a committed transaction.
        if (onInventoryChanged == null) return;
        foreach (Action listener in onInventoryChanged.GetInvocationList())
        {
            try { listener(); }
            catch (Exception exception) { Debug.LogException(exception); }
        }
    }

    private void RemoveWithoutNotification(itemData item, int quantity)
    {
        int remaining = getItemQuantity(item) - quantity;
        if (remaining == 0) inventory.Remove(item);
        else inventory[item] = remaining;
    }
}
