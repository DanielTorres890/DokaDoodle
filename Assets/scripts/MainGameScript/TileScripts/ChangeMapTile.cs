using Unity.Netcode;
using UnityEngine;

public class ChangeMapTile : TileScript
{
    public int mapGoTo;
    public int tileGoTo;
    public override void TileEvent()
    {
        if(!NetworkManager.Singleton.IsHost) { return; }
        NetworkData.Instance.TeleportPlayerRpc(NetworkData.Instance.currentPlayer, mapGoTo, tileGoTo);
        
        if (NetworkManager.Singleton.IsHost) { PlayerMoveManager.Instance.NextTurnRpc(); }
    }
}
