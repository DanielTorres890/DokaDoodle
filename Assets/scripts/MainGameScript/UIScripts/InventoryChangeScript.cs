 using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class InventoryChangeScript : NetworkBehaviour
{
    private int currentInventory = 0;
    [SerializeField] public DisplayInventory inventoryDisplay;
    [SerializeField] private InvSlotsDisplay invSlotsDisplay;
    [SerializeField] private string[] inventoryNames;
    [SerializeField] private TextMeshProUGUI nameText;
    [TextArea(3,12)]
    [SerializeField] private string[] inventoryToolTips;
    [SerializeField] private TextMeshProUGUI mouseOverText;
    [SerializeField] private TextMeshProUGUI sizeText;


    public int whomsInventory;
    public int whoInControl;
    public void OnEnable()
    {
        
    }
    public override void OnNetworkSpawn()
    {

        roundStart();
        //client checks SHOULD already be set if not then f them kids
        ClientChecks.Instance.onRoundStart.AddListener(roundStart);
        
    }   
  
    public void ResetDisplay()
    {
        
        if(NetworkData.Instance.IsAllowed(whoInControl,NetworkManager.Singleton.LocalClientId))
        {
            ResetDisplayRpc();
        }
    }
    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    private void ResetDisplayRpc(RpcParams rpcstuff = default)
    {
        if (!NetworkData.Instance.IsAllowed(whoInControl, rpcstuff.Receive.SenderClientId)) { return; }

        
        inventoryDisplay.CreateDisplay(whomsInventory, currentInventory);
        invSlotsDisplay.CreateDisplay(whomsInventory, currentInventory);
        if (nameText)
        nameText.text = inventoryNames[currentInventory];

        if (mouseOverText)
        mouseOverText.text = "";
        if(sizeText)
        sizeText.text = inventoryDisplay.inventory.container.Count.ToString() + "/" + inventoryDisplay.inventory.MAXSIZE.ToString();

       
    }

    //for some god forsaken reason my button keeps forcing itself to subscribe to inventory forward which makes 0 sense
    public void InventoryForwardFrickU()
    {

        if (NetworkData.Instance.IsAllowed(whoInControl, NetworkManager.Singleton.LocalClientId))
        {
            InventoryForwardRpc();
        }
    }
    [Rpc( SendTo.ClientsAndHost,InvokePermission = RpcInvokePermission.Everyone)]
    public void InventoryForwardRpc(RpcParams rpcstuff = default)
    {
        if (!NetworkData.Instance.IsAllowed(whoInControl, rpcstuff.Receive.SenderClientId)) { return; }

        if (currentInventory >= 3) { return; }
        
        currentInventory += 1;
        if (nameText)
        {
            nameText.text = inventoryNames[currentInventory];
            
        }
        if (mouseOverText)
        {
            mouseOverText.text = inventoryToolTips[currentInventory];
        }
        
        inventoryDisplay.CreateDisplay( whomsInventory, currentInventory);
        if(invSlotsDisplay)
        invSlotsDisplay.CreateDisplay(whomsInventory, currentInventory);
        if (sizeText)
            sizeText.text = inventoryDisplay.inventory.container.Count.ToString() + "/" + inventoryDisplay.inventory.MAXSIZE.ToString();
    }
   /* [ClientRpc( InvokePermission = RpcInvokePermission.Everyone)]
    private void InventoryForwardClientRpc(int inv)
    {
        currentInventory = inv;
        inventoryDisplay.CreateDisplay(currentInventory, NetworkData.Instance.currentPlayer);
    }*/

    public void InventoryBackFrickU()
    {
        if (NetworkData.Instance.IsAllowed(whoInControl, NetworkManager.Singleton.LocalClientId))
        {
            InventoryBackRpc();
        }
    }
    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    public void InventoryBackRpc(RpcParams rpcstuff = default)
    {
        if (!NetworkData.Instance.IsAllowed(whoInControl, rpcstuff.Receive.SenderClientId)) { return; }

        if (currentInventory <= 0) { return;  }

        currentInventory -= 1;
        if(nameText)
        {
            nameText.text = inventoryNames[currentInventory];
            
        }
        if (mouseOverText)
        {
            mouseOverText.text = inventoryToolTips[currentInventory];
        }

        inventoryDisplay.CreateDisplay(whomsInventory, currentInventory);
        if (invSlotsDisplay)
            invSlotsDisplay.CreateDisplay(whomsInventory, currentInventory);
        if (sizeText)
            sizeText.text = inventoryDisplay.inventory.container.Count.ToString() + "/" + inventoryDisplay.inventory.MAXSIZE.ToString();
    }
    public void currentMouseOver()
    {
        mouseOverText.text = inventoryToolTips[currentInventory];
    }
    public void roundStart()
    {
        whomsInventory = NetworkData.Instance.currentPlayer;
        whoInControl = NetworkData.Instance.currentPlayer;
    }
}
