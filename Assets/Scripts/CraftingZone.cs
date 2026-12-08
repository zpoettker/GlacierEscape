using System.Collections.Generic;
using UnityEngine;

public class CraftingZone : MonoBehaviour
{
    [System.Serializable]
    public class Ingredient
    {
        public ItemType type;
        public int count = 1;
    }

    [System.Serializable]
    public class Recipe
    {
        public string displayName;
        public Ingredient[] ingredients;
        public GameObject result;
    }

    public PlayerMelter player;
    public Recipe[] recipes;

    public float radius = 1.5f;
    public float stackRadius = 0.7f;
    public KeyCode craftKey = KeyCode.C;

    public string ReadyName { get; private set; }

    Recipe ready;
    PlayerSpeech speech;
    readonly List<Item> nearby = new List<Item>();

    void Start()
    {
        if (player == null) player = FindObjectOfType<PlayerMelter>();
        if (player != null) speech = player.GetComponent<PlayerSpeech>();
    }

    void Update()
    {
        ready = null;
        ReadyName = null;
        if (MapViewer.IsOpen) return;
        if (player == null || recipes == null) return;
        if (Distance(player.transform.position, transform.position) > radius) return;

        CollectNearbyItems();

        foreach (Recipe recipe in recipes)
        {
            if (!CanCraft(recipe)) continue;
            ready = recipe;
            ReadyName = string.IsNullOrEmpty(recipe.displayName) ? recipe.result.name : recipe.displayName;
            break;
        }

        if (ready != null && Input.GetKeyDown(craftKey)) Craft(ready);
    }

    public int NeededFor(ItemType type)
    {
        if (recipes == null) return 0;

        foreach (Recipe recipe in recipes)
        {
            if (recipe.ingredients == null) continue;
            foreach (Ingredient ingredient in recipe.ingredients)
                if (ingredient.type == type) return ingredient.count;
        }
        return 0;
    }

    void CollectNearbyItems()
    {
        nearby.Clear();
        foreach (Item item in Item.All)
        {
            if (!item.IsFreed) continue;
            if (Distance(item.transform.position, player.transform.position) > stackRadius) continue;
            nearby.Add(item);
        }
    }

    bool CanCraft(Recipe recipe)
    {
        if (recipe.result == null || recipe.ingredients == null || recipe.ingredients.Length == 0) return false;

        foreach (Ingredient ingredient in recipe.ingredients)
            if (Count(ingredient.type) < ingredient.count) return false;
        return true;
    }

    int Count(ItemType type)
    {
        int count = 0;
        foreach (Item item in nearby)
            if (item.type == type) count++;
        return count;
    }

    void Craft(Recipe recipe)
    {
        Vector3 spawn = player.transform.position;
        float y = nearby.Count > 0 ? nearby[0].transform.position.y : spawn.y;

        foreach (Ingredient ingredient in recipe.ingredients)
        {
            int toRemove = ingredient.count;
            for (int i = nearby.Count - 1; i >= 0 && toRemove > 0; i--)
            {
                if (nearby[i].type != ingredient.type) continue;
                Destroy(nearby[i].gameObject);
                nearby.RemoveAt(i);
                toRemove--;
            }
        }

        GameObject made = Instantiate(recipe.result, new Vector3(spawn.x, y, spawn.z), recipe.result.transform.rotation);

        Item item = made.GetComponent<Item>();
        Inventory inventory = player.GetComponent<Inventory>();
        bool taken = inventory != null && inventory.TryTake(item);

        if (speech == null) return;
        if (taken && item.type == ItemType.Staff) speech.SayPickup(item);
        else speech.SayCrafted();
    }

    static float Distance(Vector3 a, Vector3 b)
    {
        return Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.45f, 1f);
        Vector3 c = transform.position;
        Vector3 prev = c + new Vector3(radius, 0f, 0f);
        for (int i = 1; i <= 64; i++)
        {
            float a = i / 64f * Mathf.PI * 2f;
            Vector3 next = c + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
            Gizmos.DrawLine(prev, next);
            prev = next;
        }
    }
}
