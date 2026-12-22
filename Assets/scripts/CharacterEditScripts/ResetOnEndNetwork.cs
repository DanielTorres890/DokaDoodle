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
        
        
       
        
        Debug.Log("i saw that " + clientId + " tried to dc ");
        if(NetworkManager.Singleton.LocalClientId == clientId && gameObject)
        {
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
            Debug.Log("Did I " + gameObject.name + " try to destroy? ");
            Destroy(gameObject);
        }
        

    }
    
}
