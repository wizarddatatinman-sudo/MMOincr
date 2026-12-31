using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class recipeInventorySlotHandler : MonoBehaviour
{
    [SerializeField] private Image craftIcon;
    [SerializeField] private TMP_Text itemQuantityText;
    [SerializeField] private TMP_Text recipeNameText;
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField] private Button craftButton;
    [SerializeField] private craftSystem craftSystemRef;
    private recipeData recipe;

    private void OnEnable()
    {
        if (craftButton != null)
        {
            craftButton.onClick.RemoveListener(onCraftClick);
            craftButton.onClick.AddListener(onCraftClick);
        }
        Refresh();
    }

    private void OnDisable()
    {
        if (craftButton != null) craftButton.onClick.RemoveListener(onCraftClick);
    }

    public void setupSlot(recipeData newRecipe, craftSystem newCraftSystem)
    {
        recipe = newRecipe;
        craftSystemRef = newCraftSystem;
        if (recipe != null)
        {
            if (craftIcon != null) craftIcon.sprite = recipe.craftIcon;
            if (recipeNameText != null) recipeNameText.text = recipe.recipeName;
            if (itemQuantityText != null) itemQuantityText.text = recipe.resultQuantity.ToString();
        }
        Refresh();
    }

    public void updateSlot(recipeData item, int itemQuantity, craftSystem newCraftSystem)
    {
        setupSlot(item, newCraftSystem);
        if (itemQuantityText != null) itemQuantityText.text = itemQuantity.ToString();
    }

    private void Update() => Refresh();

    private void Refresh()
    {
        bool configured = craftSystemRef != null && recipe != null;
        string reason = configured ? craftSystemRef.GetBlockReason(recipe) : "Recette non configurée";
        if (craftButton != null) craftButton.interactable = configured && string.IsNullOrEmpty(reason);
        if (feedbackText != null)
        {
            feedbackText.text = configured && craftSystemRef.ActiveRecipe == recipe
                ? $"{craftSystemRef.Progress * 100f:0} %" : reason;
        }
    }

    private void onCraftClick()
    {
        if (craftSystemRef != null && recipe != null) craftSystemRef.startCraft(recipe);
        Refresh();
    }
}
