using PrimeTween;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static Unity.Netcode.NetworkSceneManager;

public class ClientChecks : NetworkBehaviour
{
    [SerializeField] private DisplayInventory display;
    [SerializeField] private InventoryChangeScript changeScript;

    [SerializeField] private GameObject confirmButtons;

    public static ClientChecks Instance { get; private set; }

    public List<string> mapNames = new List<string>();
    public DialogueScript displayText;
    public GameObject mainMenuButtons;
    public GameObject cameraControlDisplay;
    public GameObject inventoryVisuals;
    public GameObject equipButtons;
    public TileInfoDisplay tileInfoDisplay;
    

    private TextMeshProUGUI displayTxt;
    public TextMeshProUGUI rollNum;
    public UnityEvent onRoundStart;
    public GameObject combatPreview;
    public RenderTexture[] playerHeadshots;
    public UnityEvent onItemUse;//i'd like to say that im not that happy about whats going on here but this has to be better than updating stat UI every frame
    public UnityEvent onClassAbilityUse;
    public UnityEvent<int> onEventActivate;
    public Image worldEventImage;
    private bool loadedIn = false;

    public RandomItemSelect randomItemPickup;

    public Transform diceParent;
    public GameObject diceVisualPrefab;
    public List<GameObject> spawnedDice = new List<GameObject>();

    //i dont like this but i also cant imagine making it more robust would be a better use of time
    private int currentPlayerLook;
    private int currentItemId;
    private int currentInvNumber;


    public GameObject itemUsePrefab;
    public AudioClip itemUseClip;
    public List<Action> turnEndActions;
    //im gonna be so fr this whole thingy i have going on with this class is some big buns and im sorry to anyone who looks at this
    //(the main issue is im doing wayyy to much in here in the worst ways possible
   
    
    public override void OnNetworkSpawn()
    {
        
        
        
      
        

        //StartCoroutine(WaitUntilAllLoaded());
        /* if(SceneChanger.Instance.everyoneLoaded())
         {
             PreturnStuff();

             Debug.Log("fmcl bruh WHY DOES IT DO IT MULTIPLE TIMES FOR EACH CLIENT THAT LOADS IN ON THE SERVER ");
         }*/



    }
    public void Start()
    {
        turnEndActions = new List<Action>();
        SettingsManager.instance.ChangeCursorState(true);
        StartCoroutine(WaitUntilAllLoaded());
        
    }
    private void SceneStart()
    {
        
        loadedIn = false;
        //THIS SHOULD CHANGE THIS IS ONLY FOR NOW


        //kind of a mickey mouse manuever but its okay i hope
        onRoundStart.Invoke();
        
        WorldEventManager.Instance.ProgressDay();
        if (!loadedIn)
        {   
            
            if(IsHost)
            {
                Debug.Log("I'm loading a scene in ");
                if(WorldEventManager.Instance.eventsToActivate.Count > 0 || WorldEventManager.Instance.eventsToDeactivate.Count > 0)
                {
                    SceneChanger.Instance.loadClientScenesAddidtiveRpc(mapNames[1], true);
                    //NetworkManager.SceneManager.OnLoadEventCompleted += PositionCamera;
                }
                else
                {
                    SceneChanger.Instance.loadClientScenesAddidtiveRpc(mapNames[NetworkData.Instance.GetCurrentPlayer().curMap], false);
                    NetworkManager.SceneManager.OnLoadEventCompleted += ReadyToGo;
                }
            }
        }
        
        loadedIn = true;
    }
    private void PositionCamera(string sceneName, LoadSceneMode loadSceneMode, List<ulong> clientsCompleted, List<ulong> clientsTimedOut)
    {
        NetworkManager.SceneManager.OnLoadEventCompleted -= PositionCamera;
        if (IsHost)
            PositionCameraRpc();
    }

    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    private void PositionCameraRpc()
    {
        PlayerMoveManager.Instance.playerCam.Follow = null;
        if (WorldEventManager.Instance.eventsToActivate.Count > 0)
            Tween.Position(PlayerMoveManager.Instance.playerCam.transform, WorldEventManager.Instance.eventsToActivate[0].cameraPos, 2f);
        else
            Tween.Position(PlayerMoveManager.Instance.playerCam.transform, WorldEventManager.Instance.eventsToDeactivate[0].cameraPos, 2f);

    }
    //silly name bc it only exists for this
    private void McChickenWrapper(string sceneName, LoadSceneMode loadSceneMode, List<ulong> clientsCompleted, List<ulong> clientsTimedOut)
    {
        NetworkManager.SceneManager.OnLoadEventCompleted -= McChickenWrapper;

        
        StartCoroutine(WaitUntilAllLoaded2());
        
    }

    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    private void EveryoneLockInRpc()
    {
        StartCoroutine(WaitUntilLocalLoaded());
    }
    public void PreturnStuff()
    {
        //im really not sure if this is the best way, its basically saying maps dont exist until someone sees them but surely that cant be good

       
        onRoundStart.Invoke();
        Debug.Log("Did i get here?");

        


    }
    private void Awake()
    {
        
        if (Instance == null)
        {
            Instance = this;
        }

    }

    
    public void TurnStartChecks()
    {
        //i dont like this much but it is what it is
        
        
        
    }
    private void LoadWorld(string sceneName, LoadSceneMode loadSceneMode, List<ulong> clientsCompleted, List<ulong> clientsTimedOut)
    {
        if(IsHost)
        {
            NetworkManager.Singleton.SceneManager.OnUnloadEventCompleted -= LoadWorld;
            SceneChanger.Instance.loadClientScenesAddidtiveRpc(mapNames[NetworkData.Instance.GetCurrentPlayer().curMap]);
            NetworkManager.Singleton.SceneManager.OnLoadEventCompleted += ReadyToGo;
        }    
    }
    private void ReadyToGo(string sceneName, LoadSceneMode loadSceneMode, List<ulong> clientsCompleted, List<ulong> clientsTimedOut)
    {
        NetworkManager.Singleton.SceneManager.OnLoadEventCompleted -= ReadyToGo;
        ReadyToGoRpc();
    }

    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    public void ReadyToGoRpc()
    {
        StartCoroutine(EndOfFrameFirst());
    }
    private void RoundStart()
    {
        WorldEventManager.Instance.playedTurn = true;
        PlayerMoveManager.Instance.RoundStart();

        if (WorldEventManager.Instance.days == 0 && WorldEventManager.Instance.turns == 0 && WorldEventManager.Instance.weeks > 0)
        {
            //pop up one is the weekly paycheckS
            PopUpManager.Instance.PerformPopUp(1, true);
        }
        NetworkData.Instance.ProgressStatus(NetworkData.Instance.currentPlayer);
        NetworkData.Instance.GetCurrentPlayer().playerInfo[PlayerInfo.classCd] -= 1;
        bool rumble = false;
        NetworkData.Instance.players[NetworkData.Instance.currentPlayer].progressDeath();
        //at some point im probably gonna have to make this a different event but frick u
        Debug.Log("I invoked here what happened " + onRoundStart);
        onRoundStart.Invoke();
        if (NetworkData.Instance.IsAllowed())
        {
            SFXManager.Instance.PlaySFXSeperate(WorldEventManager.Instance.roundStartClip);
        }

        if (NetworkData.Instance.players[NetworkData.Instance.currentPlayer].isDead)
        {
            mainMenuButtons.SetActive(false);
            ClientChecks.Instance.DisplayDead();
          
            return;
        }

        Debug.Log("how many map tiles are there? " + MapTileSpecialEvents.Instance.mapTiles[PlayerMoveManager.Instance.mapNumber]);
        var curTile = MapTileSpecialEvents.Instance.mapTiles[PlayerMoveManager.Instance.mapNumber][NetworkData.Instance.players[NetworkData.Instance.currentPlayer].curTileId];
        foreach (var players in curTile.players)
        {

            if (players != NetworkData.Instance.players[NetworkData.Instance.currentPlayer].playerNumber && !NetworkData.Instance.players[players].isDead && PlayerMoveManager.Instance.mapTiles[NetworkData.Instance.players[NetworkData.Instance.currentPlayer].curTileId].canFight)
            {

                rumble = true;
            }
        }


        List<EntityStats> potentialCombatants = new List<EntityStats>(curTile.tileEnemy);
        foreach (var ally in curTile.partyMembers)
        {
            if (ally.allyOwner == NetworkData.Instance.GetCurrentPlayer().playerNumber || !PlayerMoveManager.Instance.mapTiles[NetworkData.Instance.players[NetworkData.Instance.currentPlayer].curTileId].canFight) { continue; }
            if (ally.isDead) { continue; }
            if (ally.boardMovementState == PlayerFollowingStates.KnockedOut) { continue; }
            potentialCombatants.Add(ally);
        }


        Debug.Log("Were there combatants? " + potentialCombatants.Count);
        if ((potentialCombatants.Count == 0 && !rumble) && !NetworkData.Instance.players[NetworkData.Instance.currentPlayer].isDead)
        {



            PlayerMoveManager.Instance.playerCam.Follow = PlayerMoveManager.Instance.playerSticks[NetworkData.Instance.currentPlayer].transform;



            int initialPopUp = 0;
            int dashUnlockPopUp = 2;
            PopUpManager.Instance.PerformPopUp(initialPopUp);
            if (NetworkData.Instance.GetCurrentPlayer().stats[Attributes.Dexterity] >= NetworkData.Instance.dashDexReq) { PopUpManager.Instance.PerformPopUp(dashUnlockPopUp, true, true); }

            var unlockedClassId = NetworkData.Instance.checkUnlockedClass(NetworkData.Instance.currentPlayer);
            if (unlockedClassId == -1)
            {

                onRoundStart.Invoke();
                mainMenuButtons.SetActive(true);
                rollNum.gameObject.transform.parent.gameObject.SetActive(false);
            }
            else
            {
                if (IsHost) { DisplayGainedClassRpc(unlockedClassId); }
            }


        }

        else
        {




            mainMenuButtons.SetActive(false);

            if (IsServer) { SyncEnemyRpc(0); }

        }
    }
    public void SpawnDiceVisual()
    {
        if (!NetworkData.Instance.IsAllowed()) { return; }
        SpawnDiceVisualRpc();
    }
    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    private void SpawnDiceVisualRpc()
    {
        int rollMultiplier = 1;

        int forcedRoll = -1;
        foreach (var status in NetworkData.Instance.GetCurrentPlayer().statuses)
        {
            var currentBuff = NetworkData.Instance.buffDataBase.GetItem[status.buffId];
            if (currentBuff is RollBuff)
            {

                rollMultiplier = (currentBuff as RollBuff).rollMultiplier;
                break;
            }
            if(currentBuff is ForceRollBuff)
            {
                rollMultiplier = 1;
                forcedRoll = (currentBuff as ForceRollBuff).forcedNumber;
                break;
            }
        }
        for(int i = spawnedDice.Count - 1; i >= 0; i--)
        {
            Destroy(spawnedDice[i]);
            spawnedDice.RemoveAt(i);
        }

        for(int i = 0; i < rollMultiplier; i++)
        {
            GameObject fab = Instantiate(diceVisualPrefab, diceParent);
            if(forcedRoll > -1) { fab.GetComponent<DiceRollerVisual>().Complete(forcedRoll); }

            spawnedDice.Add(fab);
        }

    }

    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    public void ShowConfirmItemButtonsRpc(int player, int itemId, int inventoryNum)
    {
        Debug.Log("item id");
        bool usableInBattle = NetworkData.Instance.playerInventories[player][inventoryNum].database.GetItem[itemId].battleItem;
        bool usableInWorld = NetworkData.Instance.playerInventories[player][inventoryNum].database.GetItem[itemId].overworldItem;

        if(!(usableInBattle || usableInWorld)) { return; }
        
        inventoryVisuals.SetActive(false);
        confirmButtons.SetActive(true);

        if (!usableInBattle)
        {
            confirmButtons.transform.GetChild(1).gameObject.SetActive(false);
        }
        else
        {
            confirmButtons.transform.GetChild(1).gameObject.SetActive(true);
        }
        if (!usableInWorld)
        {
            confirmButtons.transform.GetChild(0).gameObject.SetActive(false);
        }
        else
        {
            confirmButtons.transform.GetChild(0).gameObject.SetActive(true);
        }

        currentInvNumber = inventoryNum;
        currentItemId = itemId;
        currentPlayerLook = player;

    }
    public void ReturnToInv()
    {
        if(!NetworkData.Instance.IsAllowed()) { return; }
        ReturnToInvRpc();
    }
    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    private void ReturnToInvRpc()
    {
        inventoryVisuals.SetActive(true);
        
        confirmButtons.SetActive(false);
    }


    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    public void ConfirmBuffRpc()
    {
        confirmButtons.SetActive(false);
        int player = currentPlayerLook;
        int itemId = currentItemId;
        int inventoryNum = currentInvNumber;
        onItemUse.Invoke();
        inventoryVisuals.SetActive(false);
        ItemBase thisItem = NetworkData.Instance.playerInventories[player][inventoryNum].database.GetItem[itemId];
        if (thisItem.interrupt) { return; }


        thisItem.PerformItemEffect(player, NetworkData.Instance.playerInventories[player][inventoryNum]);
        
        displayText.lines.Clear();


        Tween.Delay(.5f, delegate { SFXManager.Instance.PlaySFXSeperate(itemUseClip); });
        GameObject item = Instantiate(itemUsePrefab);
        item.GetComponent<SpriteRenderer>().sprite = thisItem.itemSprite;
        GameObject currentStick = NetworkData.Instance.playerSticks[NetworkData.Instance.currentPlayer];
        item.transform.parent = currentStick.transform;
        var currentAnimator = currentStick.GetComponent<Animator>();
        currentAnimator.Play("Default");
        currentAnimator.SetTrigger("UseItem");
        displayText.lines.Add(thisItem.useText);
        Tween.Delay(3f, delegate { DelayForUse(thisItem); });

    }
    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    public void ConfirmBuffRpc(int player, int itemId, int inventoryNum)
    {

        ItemBase thisItem = NetworkData.Instance.playerInventories[player][inventoryNum].database.GetItem[itemId];

        thisItem.PerformItemEffect(player, NetworkData.Instance.playerInventories[player][inventoryNum]);
        

        displayText.lines.Clear();

        
        inventoryVisuals.SetActive(false);

        Tween.Delay(.5f, delegate { SFXManager.Instance.PlaySFXSeperate(itemUseClip); });
        GameObject item = Instantiate(itemUsePrefab);
        item.GetComponent<SpriteRenderer>().sprite = thisItem.itemSprite;
        GameObject currentStick = NetworkData.Instance.playerSticks[NetworkData.Instance.currentPlayer];
        item.transform.parent = currentStick.transform;
        var currentAnimator = currentStick.GetComponent<Animator>();
        currentAnimator.Play("Default");
        currentAnimator.SetTrigger("UseItem");
        displayText.lines.Add(thisItem.useText);
        Tween.Delay(3f, delegate { DelayForUse(thisItem); });
    }

    private void DelayForUse(ItemBase thisItem)
    {
        
        StartCoroutine(usedItem());

        if (thisItem.useClip)
            SFXManager.Instance.PlaySFXSeperate(thisItem.useClip);
        onItemUse.Invoke();
        changeScript.ResetDisplay();

    }
    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    public void HealAllyDisplayRpc(int amount, string allyName)
    {
        
        displayText.lines.Clear();

        displayText.lines.Add("Healed " + allyName + " by <color=green>" + amount.ToString() + "</color> hp");
        displayText.gameObject.SetActive(true);
        displayText.whoInControl = NetworkData.Instance.currentPlayer;
        displayText.startDialogue();

    }

    public void SlotBattleItem()
    {
        if (!NetworkData.Instance.IsAllowed()) { return; }
        SlotBattleItemRpc();
    }
    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    private void SlotBattleItemRpc()
    {
        NetworkData.Instance.players[currentPlayerLook].battleSlotItemId = currentItemId;
        confirmButtons.SetActive(false);
        
        display.gameObject.SetActive(true);
        display.transform.parent.gameObject.SetActive(true);

        changeScript.ResetDisplay();

    }

    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]

    public void RandomizedItemSelectRpc(int player, int itemId)
    {
        var playerinfo = NetworkData.Instance.players[player];
        rollNum.gameObject.transform.parent.gameObject.SetActive(false);
        randomItemPickup.ShuffleDisplay((PlayerMoveManager.Instance.mapTiles[playerinfo.curTileId] as ItemTile).items, itemId);
    }

    public void ConfirmItemPickup(int player, int itemId, int inventoryNum)
    {
        displayText.lines.Clear();

        //?displayText = ItemPickupDisplay.Instance.gameObject;
        bool overflowed = NetworkData.Instance.playerInventories[player][inventoryNum].AddItem(NetworkData.Instance.playerInventories[player][inventoryNum].database.GetItem[itemId]);


        displayText.lines.Add("Obtained a <color=blue>" + NetworkData.Instance.playerInventories[player][inventoryNum].database.GetItem[itemId].name + "</color>");
        StartCoroutine(displayItem(overflowed, player, itemId, inventoryNum));
        
        
    }

    public void GotOuchie(int damageTaken)
    {
        displayText.lines.Clear();

        displayText.lines.Add("You took <color=red>" + damageTaken.ToString() + "</color> damage");
        if(NetworkData.Instance.GetCurrentPlayer().isDead)
        {
            displayText.lines.Add("Man you're deaddd");
        }
        StartCoroutine(GetOuchDisplay());
    }
    public void GetMoney(int moneyChange)
    {
        displayText.lines.Clear();

        if(moneyChange > 0)
            displayText.lines.Add("You gained <color=green>" + moneyChange.ToString() + "</color> money");

        else
            displayText.lines.Add("You lost <color=red>" + moneyChange.ToString() + "</color> money");

        StartCoroutine(GetOuchDisplay());
    }


    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    public void SyncEnemyRpc(int encounterId)
    {

        string encounterName = PlayerCombatManager.Instance.BattleSetUp(encounterId);
        combatPreview.transform.GetChild(0).GetChild(0).GetComponent< TextMeshProUGUI>().text = NetworkData.Instance.players[NetworkData.Instance.currentPlayer].name.ToString();
        combatPreview.transform.GetChild(0).GetChild(1).GetComponent<TextMeshProUGUI>().text = "Lv. " + NetworkData.Instance.players[NetworkData.Instance.currentPlayer].playerInfo[PlayerInfo.level].ToString();
        combatPreview.transform.GetChild(0).GetChild(2).GetComponent<RawImage>().texture = playerHeadshots[NetworkData.Instance.players[NetworkData.Instance.currentPlayer].playerNumber];

        combatPreview.transform.GetChild(1).GetChild(0).GetComponent<TextMeshProUGUI>().text = encounterName;
        combatPreview.transform.GetChild(1).GetChild(1).GetComponent<TextMeshProUGUI>().text = "Lv. " + PlayerCombatManager.Instance.AvgLevel.ToString();
        foreach(var enemyCombatants in PlayerCombatManager.Instance.combatants)
        {
            if(enemyCombatants == NetworkData.Instance.GetCurrentPlayer()) { continue; }

            if(enemyCombatants is playerData)
            {
                combatPreview.transform.GetChild(1).GetChild(2).GetComponent<RawImage>().texture = playerHeadshots[(enemyCombatants as playerData).playerNumber];
                break;
            }

            if(enemyCombatants is EnemyCombat && PlayerCombatManager.Instance.EnemyDataBase.GetItem[(enemyCombatants as EnemyCombat).enemyId].enemyIcon != null)
            {
                combatPreview.transform.GetChild(1).GetChild(2).GetComponent<RawImage>().texture = PlayerCombatManager.Instance.EnemyDataBase.GetItem[(enemyCombatants as EnemyCombat).enemyId].enemyIcon;
            }
            if(enemyCombatants is PartyMember)
            {
                PartyMember enemyMember = (PartyMember)enemyCombatants;
                if(enemyMember.allyOwner == NetworkData.Instance.GetCurrentPlayer().playerNumber) { continue; }

                foreach(var allyGroup in PlayerMoveManager.Instance.playerAllies)
                {
                    if(allyGroup.ContainsKey(enemyMember))
                    {
                        combatPreview.transform.GetChild(1).GetChild(2).GetComponent<RawImage>().texture = allyGroup[enemyMember].GetComponent<TempRenderTexture>().tempRenderTexture;
                        break;
                    }
                }
                
            }
        }

        StartCoroutine(previewFight());
    }
    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    public void SyncEventRpc(int eventNum)
    {
        
        NetworkData.Instance.currentEvent = (PlayerMoveManager.Instance.mapTiles[NetworkData.Instance.players[NetworkData.Instance.currentPlayer].curTileId] as DefaultTile).events[eventNum].tileEvent;
        if(IsHost)
        SceneChanger.Instance.loadClientScenesServerRpc(NetworkData.Instance.currentEvent.SceneToGoTo);
    }
    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    public void NoEnemiesToFightRpc(int tildId)
    {
        displayText.lines.Clear();

        displayText.lines.Add("You took talked it out with everyone so they went home");
        MapTileSpecialEvents.Instance.GetCurrentTile().tileEnemy.Clear();
        StartCoroutine(NothingHappened());
    }

    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    public void WorldEventRpc(int randomNum)
    {
        Debug.Log("Step 3");
        if (WorldEventManager.Instance.eventsToActivate.Count > 0) { StartCoroutine(displayActivateEvent(randomNum)); }
        else if (WorldEventManager.Instance.eventsToDeactivate.Count > 0) { StartCoroutine(displayDeactivateEvent()); }

    }
    /* [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
     public void InitiateFightRpc()
     {
         combatPreview.transform.GetChild(0).GetComponent<TextMeshProUGUI>().text = NetworkData.Instance.players[NetworkData.Instance.currentPlayer].name.ToString();
         if (PlayerCombatManager.Instance.combatant2 is playerData)
         {
             combatPreview.transform.GetChild(1).GetComponent<TextMeshProUGUI>().text = NetworkData.Instance.players[(PlayerCombatManager.Instance.combatant2 as playerData).playerNumber].name.ToString();
         }
         else
         {
             Debug.Log(PlayerCombatManager.Instance.combatant2.name.ToString());
             combatPreview.transform.GetChild(1).GetComponent<TextMeshProUGUI>().text = PlayerCombatManager.Instance.combatant2.name.ToString();
         }
         Debug.Log(combatPreview.transform.GetChild(1).GetComponent<TextMeshProUGUI>().text);

         StartCoroutine(previewFight());
     } */


    public void DisplayDead()
    {
        displayText.lines.Clear();
        
        displayText.lines.Add(NetworkData.Instance.players[NetworkData.Instance.currentPlayer].name + " is dead for <color=red>" + (NetworkData.Instance.players[NetworkData.Instance.currentPlayer].tillRevive + 1) + "</color> turns");
        
        StartCoroutine(displayItem(false,0,0,0));//man im lazy
        
    }

    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    public void DisplayGainedClassRpc(int classId)
    {
        displayText.lines.Clear();
        displayText.lines.Add(NetworkData.Instance.players[NetworkData.Instance.currentPlayer].name + " unlocked the <color=purple>" + (NetworkData.Instance.classDataBase.GetItem[classId].className) + "</color> class\nGo to the employment office to change your class!");
        StartCoroutine(displayClassGained());

    }
    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    public void DeployTrapRpc(int tileId, int trapId)
    {
        MapTileSpecialEvents.Instance.mapTiles[PlayerMoveManager.Instance.mapNumber][tileId].trapIds.Add(trapId);
    }

    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    public void BuffEnemyRpc(int enemyId, int buffId)
    {
        PlayerMoveManager.Instance.orderedEnemies[enemyId].GainStatus(NetworkData.Instance.buffDataBase.GetItem[buffId], null);
    }

    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    public void UseClassAbilityRpc(int randomNum = 0)
    {

        NetworkData.Instance.classDataBase.GetItem[NetworkData.Instance.GetCurrentPlayer().playerClass].ClassAction(NetworkData.Instance.GetCurrentPlayer(), randomNum);

    }
    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    public void CompleteClassAbilityRpc()
    {
        displayText.lines.Clear();
        displayText.lines.Add(NetworkData.Instance.classDataBase.GetItem[NetworkData.Instance.GetCurrentPlayer().playerClass].actionUseText);

        StartCoroutine(usedAbility());
        onClassAbilityUse.Invoke();
    }
    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    public void ActivateTrapsRpc()
    {
        StartCoroutine(TrapActivates());
    }


    
    public void FreeCameraMap()
    {
        if (!NetworkData.Instance.IsAllowed()) { return; }

        FreeCameraMapRpc();
        FreeMover.Instance.FreeCamera();
        
    }

    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    private void FreeCameraMapRpc()
    {
        mainMenuButtons.SetActive(false);
        PlayerMoveManager.Instance.cameraMove = true;
        if (!NetworkData.Instance.IsAllowed()) { return; }
        FreeMover.Instance.onUndoFree.AddListener(UnfreeCameraMap);

    }

    public void UnfreeCameraMap()
    {
        if (!NetworkData.Instance.IsAllowed()) { return; }
      
        UnfreeCameraMapRpc();
    }
    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    private void UnfreeCameraMapRpc()
    {
   
        PlayerMoveManager.Instance.cameraMove = false;
        mainMenuButtons.SetActive(true);
    }
    
    private IEnumerator previewFight()
    {

        combatPreview.SetActive(true);
        yield return new WaitForSecondsRealtime(5f);
        if(IsHost)
            SceneChanger.Instance.loadClientScenesServerRpc(MapTileSpecialEvents.Instance.mapTiles[NetworkData.Instance.GetCurrentPlayer().curMap][NetworkData.Instance.GetCurrentPlayer().curTileId].battleArea);

    }
    private IEnumerator TrapActivates()
    {
        displayText.lines.Clear();
        displayText.whoInControl = NetworkData.Instance.currentPlayer;
        var trapcache = NetworkData.Instance.trapDataBase.GetTrap[MapTileSpecialEvents.Instance.mapTiles[PlayerMoveManager.Instance.mapNumber][NetworkData.Instance.players[NetworkData.Instance.currentPlayer].curTileId].trapIds[0]];
        displayText.lines.Add(trapcache.TrapString(NetworkData.Instance.GetCurrentPlayer()));
        trapcache.TrapEffect(NetworkData.Instance.players[NetworkData.Instance.currentPlayer]);
        onItemUse.Invoke();
        MapTileSpecialEvents.Instance.mapTiles[PlayerMoveManager.Instance.mapNumber][NetworkData.Instance.players[NetworkData.Instance.currentPlayer].curTileId].trapIds.RemoveAt(0);
        displayText.gameObject.SetActive(true);
        displayText.Awake();
        while (displayText.gameObject.activeSelf)
        {

            yield return null;
        }
        Debug.Log("We all step here ");
        if (MapTileSpecialEvents.Instance.mapTiles[PlayerMoveManager.Instance.mapNumber][NetworkData.Instance.players[NetworkData.Instance.currentPlayer].curTileId].trapIds.Count > 0) 
        {
            StartCoroutine(TrapActivates());
        }
        else if ( NetworkData.Instance.players[NetworkData.Instance.currentPlayer].isDead) { if(IsServer) PlayerMoveManager.Instance.NextTurnRpc(); }

        else { Debug.Log("But did we all step here? " + PlayerMoveManager.Instance.mapTiles[NetworkData.Instance.players[NetworkData.Instance.currentPlayer].curTileId].name); PlayerMoveManager.Instance.mapTiles[NetworkData.Instance.players[NetworkData.Instance.currentPlayer].curTileId].TileEvent(); }
            

    }
    private IEnumerator displayItem(bool overflow, int player, int itemId, int inventoryNum)
    {
        
        displayText.gameObject.SetActive(true);
        displayText.whoInControl = NetworkData.Instance.currentPlayer;
        displayText.Awake();
        while (displayText.gameObject.activeSelf)
        {

            yield return null;
        }
        if (inventoryNum == 3)
        {
            turnEndActions.Add(delegate { equipButtons.SetActive(true); });
            
        }
       
        if (overflow)
        {
            turnEndActions.Add(delegate
            {
                LoseItemManager.instance.finishLose.AddListener(TurnEndQueue);
                if (IsServer)
                {

                    LoseItemManager.instance.SetUp(player, inventoryNum);
                    
                    Debug.Log("Im only subbed once right?");
                }
            });
                
        }
        TurnEndQueue();

    }
    public void EquipItem()
    {
        if (!NetworkData.Instance.IsAllowed(NetworkData.Instance.currentPlayer, NetworkManager.Singleton.LocalClientId)) { return; }
        EquipItemRpc();
    }
    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    private void EquipItemRpc()
    {
        //incase anyone calls me out im well aware i dont often wait for clients to have finished but like cut me some slack
        equipButtons.SetActive(false);
        var inventory = NetworkData.Instance.playerInventories[NetworkData.Instance.currentPlayer][3];
        inventory.container[inventory.container.Count - 1].item.PerformItemEffect(NetworkData.Instance.currentPlayer, inventory);
        TurnEndQueue();
    }

    public void DontEquip()
    {
        if (!NetworkData.Instance.IsAllowed(NetworkData.Instance.currentPlayer, NetworkManager.Singleton.LocalClientId)) { return; }
        DontEquipRpc();
    }
    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    private void DontEquipRpc()
    {
        equipButtons.SetActive(false);
        TurnEndQueue();
    }
    public void TurnEndQueue()
    {
        if(turnEndActions.Count > 0)
        {
            turnEndActions[0].Invoke();
            turnEndActions.RemoveAt(0);
        }
        else
        {
            if(IsHost)
            PlayerMoveManager.Instance.NextTurnRpc();
        }
    }
    private IEnumerator GetOuchDisplay()
    {

        displayText.gameObject.SetActive(true);
        displayText.whoInControl = NetworkData.Instance.currentPlayer;
        displayText.Awake();
        while (displayText.gameObject.activeSelf)
        {

            yield return null;
        }

        if(IsHost)
        PlayerMoveManager.Instance.NextTurnRpc();


    }
    private IEnumerator NothingHappened()
    {

        displayText.gameObject.SetActive(true);
        displayText.whoInControl = NetworkData.Instance.currentPlayer;
        displayText.Awake();
        while (displayText.gameObject.activeSelf)
        {

            yield return null;
        }

        PlayerMoveManager.Instance.mapTiles[NetworkData.Instance.GetCurrentPlayer().curTileId].TileEvent();


    }
    private IEnumerator usedItem()
    {
        display.transform.parent.gameObject.SetActive(false);
        display.gameObject.SetActive(false);
        displayText.gameObject.SetActive(true);
        displayText.whoInControl = NetworkData.Instance.currentPlayer;
        displayText.Awake();
        while (displayText.gameObject.activeSelf)
        {
            
            yield return null;
        }

      
        display.transform.parent.gameObject.SetActive(true);
        display.gameObject.SetActive(true);

        int dashUnlockPopUp = 2;
        if (NetworkData.Instance.GetCurrentPlayer().stats[Attributes.Dexterity] >= NetworkData.Instance.dashDexReq) { PopUpManager.Instance.PerformPopUp(dashUnlockPopUp, true, true); }

    }
    private IEnumerator displayClassGained()
    {
        displayText.gameObject.SetActive(true);
        displayText.whoInControl = NetworkData.Instance.currentPlayer;
        displayText.Awake();
        while (displayText.gameObject.activeSelf)
        {

            yield return null;
        }
        mainMenuButtons.SetActive(true);
    }
    private IEnumerator usedAbility()
    {
        mainMenuButtons.SetActive(false);
        displayText.whoInControl = NetworkData.Instance.currentPlayer;
        displayText.gameObject.SetActive(true);
        displayText.Awake();

        mainMenuButtons.transform.GetChild(3).gameObject.GetComponent<ClassAbility>().setButtonText(); //nasty work i shouuld redo this frfr
        while (displayText.gameObject.activeSelf)
        {


            yield return null;
        }

        mainMenuButtons.SetActive(true);
    }

    private IEnumerator displayActivateEvent(int randomNum)
    {

        while (PlayerMoveManager.Instance == null)
        {
            yield return null;
            
        }
        var thisEvent = WorldEventManager.Instance.eventsToActivate[0];

        displayText.lines.Clear();
        displayText.lines = new List<string>(thisEvent.ActivateText);
        worldEventImage.sprite = thisEvent.eventDisplay;
        

        PlayerMoveManager.Instance.playerCam.Follow = null;
        Tween.Position(PlayerMoveManager.Instance.playerCam.transform, thisEvent.cameraPos, thisEvent.panDuration);

        

       
        displayText.whoInControl = NetworkData.Instance.currentPlayer;
        WorldEventManager.Instance.activeWorldEvents.Add(new WorldEventWrapper(WorldEventManager.Instance.worldDatabase.GetId[thisEvent]));
        yield return new WaitForSecondsRealtime(thisEvent.panDuration + 0.5f);

        worldEventImage.gameObject.SetActive(true);
        displayText.gameObject.SetActive(true);
        displayText.Awake();
        onEventActivate.Invoke(WorldEventManager.Instance.worldDatabase.GetId[thisEvent]);


        while (displayText.gameObject.activeSelf)
        {
            yield return null;
        }
        worldEventImage.gameObject.SetActive(false);

        thisEvent.OnActivate(randomNum);
        WorldEventManager.Instance.eventsToActivate.RemoveAt(0);
        if (WorldEventManager.Instance.currentCutscene != null || PlayerCombatManager.Instance.isRaid) { Debug.Log("STOP THE COUNT"); }

        else if (WorldEventManager.Instance.eventsToActivate.Count > 0) { StartCoroutine(displayActivateEvent(randomNum)); }

        else if (WorldEventManager.Instance.eventsToDeactivate.Count > 0 ) {  StartCoroutine(displayDeactivateEvent()); }

        else 
        {
            yield return new WaitForEndOfFrame();
            FinishCutscenes(); 
        }
    }


    private void FinishCutscenes()
    {
        if (IsHost)
        {
            Debug.Log("Did i at least try?");
            SceneChanger.Instance.UnloadClientScenesRpc(mapNames[1], true);
            NetworkManager.Singleton.SceneManager.OnUnloadEventCompleted += LoadWorld;
        }
    }
    private IEnumerator displayDeactivateEvent()
    {
        displayText.lines.Clear();
        displayText.lines.Add(WorldEventManager.Instance.eventsToDeactivate[0].DeactivateText);
        displayText.gameObject.SetActive(true);
        displayText.whoInControl = NetworkData.Instance.currentPlayer;
        
        displayText.Awake();
        if (PlayerMoveManager.Instance != null)
        {
            PlayerMoveManager.Instance.playerCam.Follow = null;
            Tween.Position(PlayerMoveManager.Instance.playerCam.transform, WorldEventManager.Instance.eventsToDeactivate[0].cameraPos, 2f);
        }
        for (int i = WorldEventManager.Instance.activeWorldEvents.Count - 1; i >= 0; i--)
        {
            if (WorldEventManager.Instance.activeWorldEvents[i].eventId == WorldEventManager.Instance.worldDatabase.GetId[WorldEventManager.Instance.eventsToDeactivate[0]])
            {
                WorldEventManager.Instance.activeWorldEvents.RemoveAt(i);
            }
        }


        

        while (displayText.gameObject.activeSelf)
        {
            yield return null;
        }
        //we pray for no desync 
        Debug.Log("did i get a chance to dc? ");
        WorldEventManager.Instance.eventsToDeactivate[0].OnDeactivate();
        WorldEventManager.Instance.eventsToDeactivate.RemoveAt(0);
        if(WorldEventManager.Instance.currentCutscene != null ) {  }
        else if (WorldEventManager.Instance.eventsToDeactivate.Count > 0) { StartCoroutine(displayDeactivateEvent()); }
        else 
        {
            yield return new WaitForEndOfFrame(); 
            FinishCutscenes(); 
        }
    }

    private IEnumerator WaitUntilAllLoaded()
    {
        while(!SceneChanger.Instance.everyoneLoaded())
        {
            yield return null;
        }
        SceneStart();


       
        
    }
    private IEnumerator WaitUntilAllLoaded2()
    {
        //the second half is sorta(?) redundant but it happened once where everyone loaded before the tiles were initialized the first time
        while (!SceneChanger.Instance.everyoneLoaded())
        {
            yield return null;
        }

        EveryoneLockInRpc();
    }
    private IEnumerator WaitUntilLocalLoaded()
    {
        //incase you wonder why this whole thing is here when technically the end of playermovemanager would guarentee all this to be true so it could be called there
        //its bc technically since awake hasn't finished the scene isnt loaded in yet so popups can't occur (racist) so i see no alternative
        while (MapTileSpecialEvents.Instance == null)
            yield return null;

        while (MapTileSpecialEvents.Instance.mapTiles == null)
            yield return null;

        while (PlayerMoveManager.Instance == null)
            yield return null;

       
        PreturnStuff();
    }
    private IEnumerator EndOfFrameFirst()
    {
        yield return new WaitForNextFrameUnit();

        RoundStart();
    }
    //specifically for undoing finder
    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    public void UndoItemUseRpc()
    {
        
        if(displayText.gameObject.activeSelf) { return; }

       
        inventoryVisuals.SetActive(true);
        display.gameObject.SetActive(true);
        display.transform.parent.gameObject.SetActive(true);
        display.gameObject.SetActive(true);
    }

    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    public void UndoClassAbilityRpc()
    {
        StartCoroutine(WaitUntilBoxGone());
    }

    //mickeymouse unlucky
    private IEnumerator WaitUntilBoxGone()
    {
        while (displayText.gameObject.activeSelf)
        {
            yield return null;
        }

        mainMenuButtons.gameObject.SetActive(true);
    }

   
}