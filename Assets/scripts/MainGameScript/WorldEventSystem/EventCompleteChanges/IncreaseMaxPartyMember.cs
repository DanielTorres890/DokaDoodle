using UnityEngine;

[CreateAssetMenu(fileName = "New Complete Action", menuName = "WorldEvents/CompleteActions/IncreaseMaxPartyMember")]
public class IncreaseMaxPartyMember : WorldEventComplete
{
    public override void CompleteAction()
    {
        foreach(var player in NetworkData.Instance.players)
        {
            player.maxPartyMembers += 1;
        }
        base.CompleteAction();
    }
}
