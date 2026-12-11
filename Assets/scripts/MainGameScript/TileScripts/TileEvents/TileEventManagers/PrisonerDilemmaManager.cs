using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class PrisonerDilemmaManager : NetworkBehaviour
{

    public GameObject confirmButtons;
    public Transform playerSelectParent;
    public Transform waitingText;
    private int selectedVote;

    public int[] votes;
    public int moneyPerWeek = 2000;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public void Start()
    {
        votes = new int[NetworkData.Instance.players.Count];
        for(int i = 0; i < votes.Length; i++)
        {
            votes[i] = -1;
        }
        TileEventManager.Instance.dialogueScript.endEvent.AddListener(CreateButtons);
        TileEventManager.Instance.dialogueScript.lines.Add("The full reward is " + (moneyPerWeek * (WorldEventManager.Instance.weeks + 1)));
    }

    
    public void CreateButtons()
    {
        playerSelectParent.parent.gameObject.SetActive(true);
        
    }
    public void SubmitVote(int voteNumber)
    {
        selectedVote = voteNumber;
        confirmButtons.SetActive(true);
        playerSelectParent.parent.gameObject.SetActive(false);
    }

    public void ConfirmVote()
    {
        confirmButtons.SetActive(false);
        playerSelectParent.parent.gameObject.SetActive(false);
        waitingText.gameObject.SetActive(true);
        ConfirmVoteRpc(selectedVote, NetworkData.Instance.ClientNumToPlayerNum(NetworkManager.Singleton.LocalClientId));
    }

    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    private void ConfirmVoteRpc(int vote, int playerNumber)
    {
    
        votes[playerNumber] = vote;
        StartCoroutine(waitForVotes());
    }
    public void GoBack()
    {
        confirmButtons.SetActive(false);
        playerSelectParent.parent.gameObject.SetActive(true);
    }

    private IEnumerator waitForVotes()
    {
        while (votes.Contains(-1))
        {
            yield return null;
        }
        waitingText.gameObject.SetActive(false);
        List<string> endDialogue = new List<string>(NetworkData.Instance.currentEvent.endDialouge);
        TileEventManager.Instance.dialogueScript.lines = new List<string>();

        int rightVotes = 0;
        for(int i = 0; i < votes.Length; i++)
        {
            
            string votedString = "<color=blue>" + NetworkData.Instance.players[i].name + "</color> voted ";

            if (votes[i] == 0)
            {
                votedString += "<color=green>Left</color>";
            }
            else
            {
                votedString += "<color=red>Right</color>";
                rightVotes++;
            }
            TileEventManager.Instance.dialogueScript.lines.Add(votedString);
        }
        int moneyPot = moneyPerWeek * (WorldEventManager.Instance.weeks + 1);
        if (!votes.Contains(0))
        {
            TileEventManager.Instance.dialogueScript.lines.Add("EVERYONE voted right so everyone loses HALF their money smh");
            foreach(var player in NetworkData.Instance.players)
            {
                player.GainMoney(-(player.playerInfo[PlayerInfo.money] / 2));
            }
        }
        else if (!votes.Contains(1))
        {
            TileEventManager.Instance.dialogueScript.lines.Add("Everyone voted left so everyone gets <color=yellow>" + Mathf.RoundToInt(moneyPot * .75f) + "</color> money YIPPE");
            foreach (var player in NetworkData.Instance.players)
            {
                player.GainMoney(Mathf.RoundToInt(moneyPot * .75f));
            }
        }
        else
        {
            string votedName = "";
            for(int i = 0; i < votes.Length; i++)
            {
                
                
                if (votes[i] == 1)
                {
                    votedName += NetworkData.Instance.players[i].name + "";
                    NetworkData.Instance.players[i].GainMoney(moneyPot / rightVotes);
                    if (i < votes.Length - 2)
                    {
                        votedName += ", ";
                    }
                    if (i == votes.Length - 2)
                    {
                        votedName += " and ";
                    }
                }
                
            }
            TileEventManager.Instance.dialogueScript.lines.Add(votedName + " voted right so so they get <color=yellow>" + Mathf.RoundToInt(moneyPot / rightVotes) + "</color> money");

        }
        
        TileEventManager.Instance.EndEvent();
        TileEventManager.Instance.dialogueScript.endEvent.RemoveListener(CreateButtons);
        confirmButtons.SetActive(false);
        playerSelectParent.parent.gameObject.SetActive(false);
    }
}
