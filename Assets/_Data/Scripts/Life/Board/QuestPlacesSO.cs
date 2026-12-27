using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Người, chỗ và món đồ để sinh việc tự động. Thêm một dòng vào đây là có thêm hàng chục việc mới.
/// Toạ độ là chỗ Tí đứng (tâm nhân vật).
/// </summary>
[CreateAssetMenu(fileName = "QuestPlaces", menuName = "SO/Life/Quest Places")]
public class QuestPlacesSO : ScriptableObject
{
    [Serializable]
    public class Person
    {
        public string NameKey;
        public Sprite Portrait;
        public Vector2 Position;
        public float TalkRadius = 3f;
    }

    [Serializable]
    public class Thing
    {
        public string NameKey;
        public Sprite Icon;
        public float Height = 1f;
    }

    [Serializable]
    public class GuardPlace
    {
        public string Chaser;
        public int Count = 1;
        public Vector2 Position;
        public Vector2 GuardPosition;
        public float Radius = 3f;
    }

    [Serializable]
    public class Trail
    {
        public List<Vector2> Points = new List<Vector2>();
    }

    [Serializable]
    public class Yard
    {
        public Vector2 Position;
        public float Radius = 7f;
    }

    public List<Person> People = new List<Person>();
    public List<Thing> Things = new List<Thing>();
    public List<GuardPlace> GuardPlaces = new List<GuardPlace>();
    public List<Trail> Trails = new List<Trail>();
    public List<Yard> Yards = new List<Yard>();
    [Tooltip("Chỗ bọn trẻ nấp khi chơi trốn tìm")]
    public List<Vector2> HidePoints = new List<Vector2>();
    public List<Sprite> HideKids = new List<Sprite>();

    [Tooltip("Lúa, bắp cải, bí đỏ")]
    public List<Sprite> CropIcons = new List<Sprite>();
    public Vector2 FarmPoint;
    public List<FruitTree> FruitTrees = new List<FruitTree>();
    public List<Vector2> HerdStarts = new List<Vector2>();
    [Tooltip("Chuồng vịt")]
    public Vector2 HerdPen;
    public List<GameSpot> Games = new List<GameSpot>();

    /// <summary>Cây có quả để ném dép cho rụng.</summary>
    [Serializable]
    public class FruitTree
    {
        [Tooltip("Chỗ Tí đứng ném")]
        public Vector2 Position;
        [Tooltip("Chỗ các quả treo trên tán cây")]
        public List<Vector2> Fruits = new List<Vector2>();
    }

    [Serializable]
    public class GameSpot
    {
        public string Id;
        public Vector2 Position;
        public Sprite Icon;
    }

    public Vector2 FishPoint;
}
