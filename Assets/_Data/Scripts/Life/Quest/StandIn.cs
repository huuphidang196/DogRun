using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ai đang đóng vai trong một bước nhiệm vụ (bé Na đi học, con Tracker dẫn đường) thì bản đứng sẵn trong làng tạm ẩn,
/// để không thấy hai người giống hệt nhau.
/// </summary>
public static class StandIn
{
    private static readonly List<GameObject> _Step = new List<GameObject>();
    private static readonly List<GameObject> _Stay = new List<GameObject>();

    /// <summary>Vào bước mới: trả lại người của bước trước, ẩn người của bước này.</summary>
    public static void Hide(QuestStep step)
    {
        Show(_Step);

        if (!string.IsNullOrEmpty(step.Actor))
            foreach (string id in step.Actor.Split(',')) HideOne(id, _Step);

        foreach (QuestProp prop in step.Props)
            if (!string.IsNullOrEmpty(prop.Actor)) HideOne(prop.Actor, prop.IsStay ? _Stay : _Step);
    }

    /// <summary>Xong việc hoặc bỏ việc: ai về chỗ nấy.</summary>
    public static void ShowAll()
    {
        Show(_Step);
        Show(_Stay);
    }

    private static void Show(List<GameObject> list)
    {
        foreach (GameObject target in list) if (target != null) target.SetActive(true);
        list.Clear();
    }

    private static void HideOne(string id, List<GameObject> list)
    {
        GameObject target = Find(id);
        if (target == null || !target.activeSelf) return;

        target.SetActive(false);
        list.Add(target);
    }

    private static GameObject Find(string id)
    {
        if (id.StartsWith("cho_"))
        {
            if (DogYard.Instance == null) return null;
            DogObjCtrl dog = DogYard.Instance.Dogs.Find(x => x.DogConfig != null && "cho_" + x.DogConfig.DogType == id);
            return dog != null && dog != CompanionManager.CurrentDog ? dog.gameObject : null;
        }

        VillagerTalk villager = VillagerTalk.Find("npc." + (id == "ong_bay" ? "bay" : id));
        return villager != null ? villager.gameObject : null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _Step.Clear();
        _Stay.Clear();
    }
}
