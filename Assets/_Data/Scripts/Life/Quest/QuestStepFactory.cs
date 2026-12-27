using UnityEngine;

/// <summary>Chọn cách chơi theo loại bước.</summary>
public static class QuestStepFactory
{
    public static QuestStepRunner Create(QuestStepType type)
    {
        switch (type)
        {
            case QuestStepType.Talk: return new TalkStep();
            case QuestStepType.Reach: return new ReachStep();
            case QuestStepType.Pick: return new PickStep();
            case QuestStepType.Deliver: return new DeliverStep();
            case QuestStepType.Collect: return new CollectStep();
            case QuestStepType.Catch: return new CatchStep();
            case QuestStepType.Herd: return new HerdStep();
            case QuestStepType.Escort: return new EscortStep();
            case QuestStepType.Hit: return new HitStep();
            case QuestStepType.Guard: return new GuardStep();
            case QuestStepType.Race: return new RaceStep();
            case QuestStepType.Fish: return new FishStep();
            case QuestStepType.Give: return new GiveStep();
            case QuestStepType.Serve: return new ServeStep();
            case QuestStepType.Sneak: return new SneakStep();
            case QuestStepType.Avoid: return new AvoidStep();
            case QuestStepType.Trail: return new TrailStep();
            case QuestStepType.Follow: return new FollowStep();
            case QuestStepType.Place: return new PlaceStep();
            case QuestStepType.MiniGame: return new MiniGameStep();
            case QuestStepType.Wait: return new WaitStep();
            case QuestStepType.Shuttle: return new ShuttleStep();
            case QuestStepType.Listen: return new ListenStep();
            case QuestStepType.Dig: return new DigStep();
            case QuestStepType.Duel: return new DuelStep();
            case QuestStepType.Crowd: return new CrowdStep();
            case QuestStepType.Parade: return new ParadeStep();
            default: return new ReachStep();
        }
    }
}
