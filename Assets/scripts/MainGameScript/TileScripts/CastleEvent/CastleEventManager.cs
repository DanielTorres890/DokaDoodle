using System;
using System.Collections.Generic;
using System.Net.Mail;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;

public class CastleEventManager : NetworkBehaviour
{
    public GameObject MainMenu;

    public GameObject RestMenu; //okay not really a menu but frick u

    public GameObject textObject;

    public CastleActionsWrapper[] events;
    

    void Start()
    {
        NetworkData.Instance.GetCurrentPlayer().playerSpawnTile = NetworkData.Instance.GetCurrentPlayer().curTileId;
        NetworkData.Instance.GetCurrentPlayer().playerSpawnMap = NetworkData.Instance.GetCurrentPlayer().curMap;
        if(events == null) { return; }
        for(int i = 0; i < events.Length; i++)
        {
            bool conditionsMet = true;

            foreach(var condition in events[i].conditions)
            {
                if (!condition.CanBeginQuest())
                {
                    conditionsMet = false;
                }
            }
            if(conditionsMet)
            {
                TileEventManager.Instance.dialogueScript.lines = new List<string>(events[i].dialogue);
                TileEventManager.Instance.dialogueScript.gameObject.SetActive(true);
                UnityAction quickEvent = delegate
                {
                    MainMenu.SetActive(true);
                };

                TileEventManager.Instance.dialogueScript.endEvent.AddListener(quickEvent);
                TileEventManager.Instance.dialogueScript.endEvent.AddListener(delegate { TileEventManager.Instance.dialogueScript.endEvent.RemoveListener(quickEvent); });
                TileEventManager.Instance.dialogueScript.startDialogue();
                MainMenu.SetActive(false);
                break;
            }

        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    public void SetMainMenuVisible(bool visibility)
    {
        if (NetworkData.Instance.IsAllowed(NetworkData.Instance.currentPlayer, NetworkManager.Singleton.LocalClientId))
        {
            SetMainMenuVisibleRpc(visibility);
        }

    }

    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    private void SetMainMenuVisibleRpc(bool visibility)
    {
        MainMenu.SetActive(visibility);

    }

    public void SetRestMenuVisible(bool visibility)
    {

        if (NetworkData.Instance.IsAllowed(NetworkData.Instance.currentPlayer, NetworkManager.Singleton.LocalClientId))
        {
            SetRestMenuVisibleRpc(visibility);
            SetMainMenuVisible(!visibility);
        }

    }

    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    private void SetRestMenuVisibleRpc(bool visibility)
    {

        RestMenu.SetActive(visibility);

    }

    public void Rest()
    {

        if (NetworkData.Instance.IsAllowed(NetworkData.Instance.currentPlayer, NetworkManager.Singleton.LocalClientId))
        {
            RestRpc();
        }
    }

    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    private void RestRpc()
    {
       

        NetworkData.Instance.GetCurrentPlayer().healHp(99999);
        foreach(var ally in NetworkData.Instance.GetCurrentPlayer().partyMembers)
        {
            ally.Revive();
            ally.healHp(9999);
        }
        MainMenu.SetActive(false);
        RestMenu.SetActive(false);
        textObject.SetActive(false);
        TileEventManager.Instance.dialogueScript.lines.Clear();
        TileEventManager.Instance.dialogueScript.lines = new List<string>() { "Mimimiimimimi" };

        TileEventManager.Instance.EndEvent();

    }
    public void Leave()
    {
        if (NetworkData.Instance.IsAllowed(NetworkData.Instance.currentPlayer, NetworkManager.Singleton.LocalClientId))
        {
            LeaveRpc();
        }
    }

    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    private void LeaveRpc()
    {

        MainMenu.SetActive(false);
        RestMenu.SetActive(false);
        textObject.SetActive(false);
        TileEventManager.Instance.dialogueScript.lines.Clear();
        TileEventManager.Instance.dialogueScript.lines = new List<string>(NetworkData.Instance.currentEvent.endDialouge);

        TileEventManager.Instance.EndEvent();
    }
}

[System.Serializable]
public class CastleActionsWrapper
{
    public QuestCondition[] conditions;
    public List<string> dialogue;

}