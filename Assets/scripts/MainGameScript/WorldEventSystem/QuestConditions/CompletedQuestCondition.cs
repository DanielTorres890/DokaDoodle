using UnityEngine;

[CreateAssetMenu(fileName = "New Quest Condition", menuName = "WorldEvents/QuestCondition/CompletedQuestCondition")]
public class CompletedQuestCondition : QuestCondition
{
    public WorldEventBase questToCheck;

    [Tooltip("True = Quest not completed")]
    public bool invert = false;

    public override bool CanBeginQuest()
    {
        bool canBegin = false;
        if (WorldEventManager.Instance.completeWorldEvents.Contains(questToCheck))
        {
            canBegin = true;
        }

        if (invert)
        {
            canBegin = !canBegin;
        }
        return canBegin;

    }
}
