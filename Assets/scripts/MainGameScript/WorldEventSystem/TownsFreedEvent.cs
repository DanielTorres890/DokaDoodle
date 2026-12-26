using UnityEngine;

[CreateAssetMenu(fileName = "New Money Event", menuName = "WorldEvents/TownFreedEvent")]
public class TownsFreedEvent : WorldEventBase
{

    
    public int[] tileIds;

    public override bool Condition(int turns)
    {
        if (MapTileSpecialEvents.Instance.mapTiles[1] == null) {  return false; }

        for(int i = 0; i < tileIds.Length; i++)
        {
            if (MapTileSpecialEvents.Instance.mapTiles[1][tileIds[i]].tileEnemy.Count > 0)
            {
                return false;
            }
        }

        return true;
    }

    public override void OnActivate(int randomNum)
    {
        base.OnActivate(randomNum);
    }
    public override void OnDeactivate()
    {
        base.OnDeactivate();
    }
}
