using UnityEngine;

[CreateAssetMenu(fileName = "New Quest Condition", menuName = "WorldEvents/QuestCondition/PlayerOnTileCondition")]
public class PlayerOnTileCondition : QuestCondition
{
    public int mapId;
    public int tileId;

    public override bool CanBeginQuest()
    {
        if (MapTileSpecialEvents.Instance.mapTiles[mapId] == null) { return  false; }
        if (MapTileSpecialEvents.Instance.mapTiles[mapId][tileId] == null) { return false; }

        if (MapTileSpecialEvents.Instance.mapTiles[mapId][tileId].players.Count <= 0) { return false; }

        return true;
    }
}
