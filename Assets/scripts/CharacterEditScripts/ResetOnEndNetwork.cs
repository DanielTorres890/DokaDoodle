using Unity.Netcode;
using UnityEngine;

public class ResetOnEndNetwork : NetworkBehaviour
{
    public override void OnNetworkSpawn()
    {
      
        NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
    }


    private void OnClientDisconnected(ulong clientId)
    {
    
        NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
        if(NetworkManager.Singleton.LocalClientId == clientId && gameObject)
        Destroy(gameObject);

    }
    
}
