using UnityEngine;

[CreateAssetMenu(fileName = "NewRecipe", menuName = "MMOincr/Recipe")]
public class recipeData : ScriptableObject
{
    public string recipeName;
    public ingredientData[] ingredients;
    public itemData resultItem;
    public int resultQuantity;
    public float craftDuration;
    public int requiredLevel;
    public Sprite craftIcon;
}
