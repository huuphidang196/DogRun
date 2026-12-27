using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Dãy quà của sổ mùa: mười mốc, mỗi mốc một món thường và một món của sổ mùa đã mua.</summary>
[CreateAssetMenu(fileName = "SeasonPass", menuName = "SO/Life/Season Pass")]
public class SeasonPassSO : ScriptableObject
{
    [Serializable]
    public class Gift
    {
        public Sprite Icon;
        [Tooltip("Key chữ dưới hình, có {0} là số lượng")]
        public string TextKey;
        public int Money;
        public ItemType Item;
        public int Amount;
        [Tooltip("Tặng hẳn một món trong cửa hàng")]
        public string ShopItemId;
    }

    [Serializable]
    public class Tier
    {
        public Gift Free = new Gift();
        public Gift Paid = new Gift();
    }

    public int PointsPerTier = 24;
    public List<Tier> Tiers = new List<Tier>();
}
