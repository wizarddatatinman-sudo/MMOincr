using System;
using UnityEngine;
using UnityEngine.UI;

public class craftSystem : MonoBehaviour
{
    [SerializeField] private gameClock clockRef;
    [SerializeField] private inventorySystem inventoryRef;
    [SerializeField] private xpSystem xpRef;
    [SerializeField] private Image craftProgressBar;
    [SerializeField] private recipeData recipeRef; // Legacy fixed-recipe button.
    [SerializeField, Min(0)] private int xpPerCraft = 20;

    private bool isCrafting;
    private bool startingOrCompleting;
    private double startCraftTime;
    private float activeDuration;
    private itemData activeResult;
    private int activeQuantity;
    private int activeXp;

    public bool IsCrafting => isCrafting;
    public recipeData ActiveRecipe { get; private set; }
    public float Progress { get; private set; }
    public string LastFeedback { get; private set; } = "";
    public event Action onCraftChanged;

    private void Awake()
    {
        if (clockRef == null) clockRef = FindObjectOfType<gameClock>();
        if (inventoryRef == null) inventoryRef = FindObjectOfType<inventorySystem>();
        if (xpRef == null) xpRef = FindObjectOfType<xpSystem>();
        SetProgress(0f);
    }

    public string GetBlockReason(recipeData recipe)
    {
        if (isCrafting || startingOrCompleting) return "Fabrication en cours";
        if (clockRef == null || inventoryRef == null || xpRef == null) return "Systèmes non configurés";
        if (recipe == null || recipe.resultItem == null ||
            recipe.resultQuantity <= 0 || recipe.craftDuration <= 0f ||
            float.IsNaN(recipe.craftDuration) || float.IsInfinity(recipe.craftDuration) ||
            recipe.requiredLevel < 0 || recipe.ingredients == null || recipe.ingredients.Length == 0)
            return "Recette invalide";
        if (clockRef.IsPaused) return "Horloge en pause";
        if (xpRef.getCurrentLevel() < recipe.requiredLevel) return $"Niveau {recipe.requiredLevel} requis";
        if (!inventoryRef.CanConsumeIngredients(recipe.ingredients)) return "Composants insuffisants";
        return "";
    }

    public bool canCraft() => canCraft(recipeRef);
    public bool canCraft(recipeData recipe) => string.IsNullOrEmpty(GetBlockReason(recipe));

    // Both previous public entry points are preserved.
    public void startCraft() => TryStartCraft(recipeRef);
    public void startCraft(recipeData recipe) => TryStartCraft(recipe);

    public bool TryStartCraft(recipeData recipe)
    {
        string blocked = GetBlockReason(recipe);
        if (!string.IsNullOrEmpty(blocked))
        {
            LastFeedback = blocked;
            return false;
        }

        // Snapshot output parameters; changing a ScriptableObject mid-run cannot
        // change the already committed craft. Block reentrant clicks before inventory events.
        startingOrCompleting = true;
        try
        {
            var result = recipe.resultItem;
            int quantity = recipe.resultQuantity;
            float duration = recipe.craftDuration;
            int xp = Mathf.Max(0, xpPerCraft);
            if (!inventoryRef.TryConsumeIngredients(recipe.ingredients))
            {
                LastFeedback = "Composants insuffisants";
                return false;
            }
            activeResult = result;
            activeQuantity = quantity;
            activeDuration = duration;
            activeXp = xp;
            startCraftTime = clockRef.TotalGameSeconds;
            ActiveRecipe = recipe;
            isCrafting = true;
            LastFeedback = "Fabrication : " + recipe.recipeName;
            SetProgress(0f);
        }
        finally { startingOrCompleting = false; }

        onCraftChanged?.Invoke();
        return true;
    }

    private void Update()
    {
        if (!isCrafting || startingOrCompleting || clockRef == null) return;
        float progress = Mathf.Clamp01((float)((clockRef.TotalGameSeconds - startCraftTime) / activeDuration));
        SetProgress(progress);
        if (progress < 1f) return;
        CompleteCraft();
    }

    private void SetProgress(float value)
    {
        Progress = value;
        if (craftProgressBar != null) craftProgressBar.fillAmount = value;
    }

    private void CompleteCraft()
    {
        // Keep the lock through inventory and XP events to protect against double credit.
        startingOrCompleting = true;
        try
        {
            inventoryRef.addItem(activeResult, activeQuantity);
            xpRef.addXp(activeXp);
            LastFeedback = $"{activeQuantity} × {activeResult.itemName} (+{activeXp} XP)";
        }
        finally
        {
            isCrafting = false;
            ActiveRecipe = null;
            activeResult = null;
            activeQuantity = 0;
            SetProgress(0f);
            startingOrCompleting = false;
        }
        onCraftChanged?.Invoke();
    }
}
