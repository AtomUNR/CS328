#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>Fills the Rest Area room: a shopkeeper (placeholder art), a healing spring, and the shop catalog.</summary>
public static class RestAreaPopulator
{
    private const string CatalogPath = "Assets/Data/Shop/ShopCatalog.asset";

    public static void Populate(TowerClimbBuilder.RoomSpec room)
    {
        ShopCatalog catalog = EnsureCatalog();
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/ENTIRE GAME FONT.asset");
        Sprite blob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        Transform content = room.root.Find("Content");

        // Shopkeeper: placeholder gold blob. Swap the sprite on the SpriteRenderer for real art.
        var keeper = new GameObject("Shopkeeper", typeof(SpriteRenderer), typeof(CircleCollider2D), typeof(Shopkeeper));
        keeper.transform.SetParent(content, false);
        keeper.transform.position = new Vector3(room.center.x + 4f, room.center.y + 2f, 0f);
        keeper.transform.localScale = new Vector3(3f, 3f, 1f);
        var sr = keeper.GetComponent<SpriteRenderer>();
        sr.sprite = blob; sr.color = new Color(1f, 0.85f, 0.4f); sr.sortingOrder = 5;
        var trigger = keeper.GetComponent<CircleCollider2D>();
        trigger.isTrigger = true; trigger.radius = 2.2f;
        var body = new GameObject("Body", typeof(BoxCollider2D));      // solid so the player cannot walk through
        body.transform.SetParent(keeper.transform, false);
        body.GetComponent<BoxCollider2D>().size = new Vector2(0.5f, 0.4f);
        var so = new SerializedObject(keeper.GetComponent<Shopkeeper>());
        so.FindProperty("catalog").objectReferenceValue = catalog;
        so.FindProperty("font").objectReferenceValue = font;
        so.ApplyModifiedProperties();

        // Healing spring.
        var spring = new GameObject("RestSpring", typeof(SpriteRenderer), typeof(CircleCollider2D), typeof(RestSpring));
        spring.transform.SetParent(content, false);
        spring.transform.position = new Vector3(room.center.x - 4f, room.center.y + 2f, 0f);
        spring.transform.localScale = new Vector3(2.5f, 2.5f, 1f);
        var ssr = spring.GetComponent<SpriteRenderer>();
        ssr.sprite = blob; ssr.color = new Color(0.4f, 0.85f, 1f); ssr.sortingOrder = 5;
        var st = spring.GetComponent<CircleCollider2D>();
        st.isTrigger = true; st.radius = 1.8f;
    }

    private static ShopCatalog EnsureCatalog()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<ShopCatalog>(CatalogPath);
        if (catalog != null) return catalog;
        System.IO.Directory.CreateDirectory("Assets/Data/Shop");
        catalog = ScriptableObject.CreateInstance<ShopCatalog>();
        var heal = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Data/Items/(ITEM) BIG HEAL.asset");
        var swift = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Data/Items/(ITEM) Swiftness Potion.asset");
        // Placeholder prices: change them in the asset.
        catalog.entries = new[]
        {
            new ShopCatalog.Entry { item = heal, price = 30 },
            new ShopCatalog.Entry { item = swift, price = 20 },
        };
        AssetDatabase.CreateAsset(catalog, CatalogPath);
        AssetDatabase.SaveAssets();
        return catalog;
    }
}
#endif
