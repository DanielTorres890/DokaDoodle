using UnityEngine;

[CreateAssetMenu(fileName = "New Quest Condition", menuName = "WorldEvents/QuestCondition/ANDCondition")]
public class ANDQuestCondition : QuestCondition
{
    public QuestCondition condition1;
    public QuestCondition condition2;

    public override bool CanBeginQuest()
    {
        return condition1.CanBeginQuest() && condition2.CanBeginQuest();
    }
}
