using System;
using UnityEngine;

/// <summary>
/// What a shopkeeper sells. To add an item to the shop:
///   1. Create an Item asset (Create > Battle Tower > Item) and give it a name, icon, effect and amount.
///   2. Open the Shop Catalog asset (Assets/Data/Shop/ShopCatalog) and add a row: drag the item in and type a price.
/// Nothing else is needed.
/// </summary>
[CreateAssetMenu(fileName = "ShopCatalog", menuName = "Battle Tower/Shop Catalog")]
public sealed class ShopCatalog : ScriptableObject
{
    [Serializable]
    public struct Entry
    {
        public ItemData item;
        [Min(0)] public int price;
    }

    public Entry[] entries = new Entry[0];
}
