using UnityEngine;

[CreateAssetMenu(fileName = "New Quest Condition", menuName = "WorldEvents/QuestCondition/EventOccuring")]
public class EventOccuring : QuestCondition
{
    public WorldEventBase eventToCheck;

    [Tooltip("True = Quest not completed")]
    public bool invert = false;

    public override bool CanBeginQuest()
    {
        bool canBegin = false;
        foreach(var worldEvent in WorldEventManager.Instance.activeWorldEvents)
        {
            if(worldEvent.eventId == WorldEventManager.Instance.worldDatabase.GetId[eventToCheck])
            {
                canBegin = true;
            }
        }
        if (invert)
        {
            canBegin = !canBegin;
        }
        return canBegin;
    }
}
