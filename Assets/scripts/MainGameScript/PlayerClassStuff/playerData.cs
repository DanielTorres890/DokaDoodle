using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;


[System.Serializable]
public class playerData : EntityStats
{
    
    public int playerClass;

    public int playerFace;
    public int playerHair;
    public int playerNumber;
    public int victoryAnimId;

    public int curTileId;
    public int curMap;

    public int battleSlotItemId;

    public int[] maxInventorySizes = new int[4];


    public Dictionary<PlayerInfo, int> playerInfo = new Dictionary<PlayerInfo, int>
    {
        {PlayerInfo.xp, 0 },
        {PlayerInfo.level, 1 },
        {PlayerInfo.money, 1500 },
        {PlayerInfo.fame, 0 },
        {PlayerInfo.classCd, 0 },

    };
    
    public List<int> seenPopups = new List<int>();
    public List<int> unlockedHairIds = new List<int>
    {
        0, 1, 2, 3, 4, 5, 6, 7
    };
    public List<int> unlockedFaceIds = new List<int>
    {
        0, 1, 2, 3, 4, 5, 6
    };
    public List<int> unlockedWinIds = new List<int>
    {
        0, 1
    };
    public int tillRevive;

    public int playerSpawnTile;
    public int playerSpawnMap;

    //this may get scrapped at somep point
    public Dictionary<ItemType, int> equipItems = new Dictionary<ItemType, int>
    {
        { ItemType.Equipment , -1 },
        { ItemType.Shield, -1 },
    };

    public Dictionary<int,int> ownedTowns = new Dictionary<int, int>();

    //should add new ones as they're unlocked instead of them already existing
    //but every player always has these 3
    //and incase we're worried about imaginary numbers the int represents the class id
    public Dictionary<int,PlayerClassProgress> playerClassProgress = new Dictionary<int, PlayerClassProgress>
    {
        { 0, new PlayerClassProgress() },
        { 1, new PlayerClassProgress() },
        { 2, new PlayerClassProgress() },

    };


    public List<PartyMember> partyMembers = new List<PartyMember>();
    public int maxPartyMembers = 1;

    public playerData()
    {
        playerClass = 0;
        name = "";
        playerFace = 0;
        playerHair = 0;
        curTileId = 0;
        curMap = 0;
        playerSpawnTile = 0;
        battleSlotItemId = -1;
   
    }
    public playerData(int PlayerClass, FixedString32Bytes PlayerName, int PlayerFace, int PlayerHair)
    {
        playerClass = PlayerClass;
        name = PlayerName.ToString();
        playerFace = PlayerFace;
        playerHair = PlayerHair;
        curTileId = 0;
        curMap = 0;
        playerSpawnTile = 0;
        battleSlotItemId = -1;

    } 
    
    public void setCombatActions()
    {
        this.attacks.Clear();
        //bool hasOffense = false;
        battleSlotItemId = -1;
        foreach(var item in NetworkData.Instance.playerInventories[playerNumber][0].container)
        {
            if(item.item.battleItem)
            {
                battleSlotItemId = NetworkData.Instance.playerInventories[playerNumber][0].database.GetId[item.item];
                break;
            }
        }

        this.attacks.Add(NetworkData.Instance.classDataBase.GetItem[playerClass].basicAttackAbility);
        if (equipItems[ItemType.Equipment] != -1)
        {
            foreach(var attack in (NetworkData.Instance.playerInventories[playerNumber][3].database.GetItem[equipItems[ItemType.Equipment]] as WeaponItem).attack)
            {
                this.attacks.Add(attack);
            }
        }


        for (int i = 0; i < NetworkData.Instance.playerInventories[playerNumber][1].container.Count; i++)
        {
            var thisWeapon = NetworkData.Instance.playerInventories[playerNumber][1].getItem(i) as WeaponItem;
         
            if (!UsableItem(thisWeapon)) { continue; }

 
            foreach (var attack in thisWeapon.attack)
            {
                if (!attack.meetsRequirement(this)) { continue; }

                if (this.attacks.Contains(attack)) { continue; }


                this.attacks.Add(attack);
            }
            
        }
        for (int i = 0; i < NetworkData.Instance.playerInventories[playerNumber][2].container.Count; i++)
        {
            var thisWeapon = NetworkData.Instance.playerInventories[playerNumber][2].getItem(i) as WeaponItem;
        
            if (!UsableItem(thisWeapon)) { continue; }

            foreach (var attack in thisWeapon.attack)
            {
                if (!attack.meetsRequirement(this)) { continue; }

                if (this.attacks.Contains(attack)) { continue; }


                this.attacks.Add(attack);
            }

        }

        this.attacks.Add(NetworkData.Instance.classDataBase.GetItem[playerClass].combatAbility);
        
    }
    public FixedString32Bytes getName()
    {
        return name;
    }
   
    public ItemBase LoseSomething()
    {
        int whattolose = Random.Range(1, 30);
        if (whattolose > 0 && whattolose < 50)
        {

            for (int k = 0; k < NetworkData.Instance.playerInventories[this.playerNumber].Count; k++)
            {

                if (NetworkData.Instance.playerInventories[this.playerNumber][k].container.Count > 0)
                {

                    int itemLost = Random.Range(0, NetworkData.Instance.playerInventories[this.playerNumber][k].container.Count);
                    ItemBase item = NetworkData.Instance.playerInventories[this.playerNumber][k].container[itemLost].item;
                    NetworkData.Instance.LoseItemRpc(playerNumber,itemLost,k);
                    return item;
                    ;

                }
            }


        }
       
        return null;
    }
    public void death(int turnsDead = -1, bool backToBase = true)
    {
        this.isDead = true;
        this.tillRevive = turnsDead;
        if(WorldEventManager.Instance.weeks <= 0)
        {
            this.tillRevive = 0;
        }
        this.stats[Attributes.Health] = 0;
        
        

        if (backToBase)
        {

            
           TeleportPlayer(this.playerSpawnMap, this.playerSpawnTile);

        }
        for (int i = 0; i < partyMembers.Count; i++)
        {
            if (partyMembers[i].boardMovementState == PlayerFollowingStates.WithOwner)
            {
                partyMembers[i].Die();
            }
        }

        if (turnsDead == -1)
        {
            this.tillRevive = Random.Range(1,1); //man random numbers suck buns
        }

    }
    
    public void progressDeath()
    {
        if(!isDead ) { return; }
        this.tillRevive--;
        if (tillRevive < 0)
        {
            Debug.Log("You have revived");
            isDead = false;
            tillRevive = 0;
            this.stats[Attributes.Health] = this.stats[Attributes.MaxHealth];
            PostStatusStatCalc();
        }
    }

    public int gainXp(int xp)
    {
        int levelsGained = 0;
        this.playerInfo[PlayerInfo.xp] += xp;

        while (this.playerInfo[PlayerInfo.xp] > 35 * Mathf.Pow((float)this.playerInfo[PlayerInfo.level], 1.75f)) 
        {
            this.playerInfo[PlayerInfo.level] += 1;
            levelsGained++;
            foreach( var stat in NetworkData.Instance.classDataBase.GetItem[this.playerClass].levelUpStats)
            {
                this.ChangeBaseStat(stat.attribute, stat.value);

            }
            PostStatusStatCalc();

        }

        return levelsGained;

    }
    public int gainClassXp(int xp)
    {

        if(this.playerClassProgress[playerClass].level >= NetworkData.Instance.classDataBase.GetItem[playerClass].classXpRequirements.Length) { return 0; }


        this.playerClassProgress[playerClass].xp += xp;
        if (this.playerClassProgress[playerClass].xp >= NetworkData.Instance.classDataBase.GetItem[playerClass].classXpRequirements[this.playerClassProgress[playerClass].level])
        {
            this.playerClassProgress[playerClass].level += 1;
          
            return 1;
        }
        return 0;
    }
    

    public void GainMoney(int amount)
    {
        playerInfo[PlayerInfo.money] += amount;
    }
    public void UnequipItem(ItemType type)
    {
        var temp = NetworkData.Instance.players[playerNumber].equipItems[type];
        NetworkData.Instance.players[playerNumber].equipItems[type] = -1;

        InventoryObject temp2;
        if (type == ItemType.Magic)
        {
            temp2 = NetworkData.Instance.playerInventories[playerNumber][2];
        }
        else if(type == ItemType.PhysicalAbility)
        {
            temp2 = NetworkData.Instance.playerInventories[playerNumber][1];
        }
        else
        {
            temp2 = NetworkData.Instance.playerInventories[playerNumber][3];
        }
        foreach (var attrib in temp2.database.GetItem[temp].buffs)
        {
            NetworkData.Instance.players[playerNumber].stats[attrib.attribute] -= attrib.value;
        }

        foreach(var status in (temp2.database.GetItem[temp] as WeaponItem).onEquipBuffs)
        {
            NetworkData.Instance.players[playerNumber].RemoveStatus(NetworkData.Instance.buffDataBase.GetId[status]);
        }
    }
    private bool UsableItem(WeaponItem item)
    {

        bool canUse = true;
      
        foreach (var attribs in item.skillRequirements)
        {
            
            if (stats[attribs.attribute] < attribs.value) { canUse = false; break; }
        }
        return canUse;
        
    }
    public bool CanAfford(int cost)
    {
        return playerInfo[PlayerInfo.money] >= cost;
    }

    public void GainTown(SpecialTileEventHold tileInfo)
    {

        if(tileInfo.tileOwner != -1)
        {
            NetworkData.Instance.players[tileInfo.tileOwner].LoseTown(tileInfo);
        }
        int TileId = -1;
        //id like to say that for the record this depresses me
        if (MapTileSpecialEvents.Instance.mapTiles[1] == null) { return; }
        for (int i = 0; i < MapTileSpecialEvents.Instance.mapTiles[1].Length; i++)
        {
            if (MapTileSpecialEvents.Instance.mapTiles[1][i] == tileInfo)
            {
                Debug.Log("did i find this out? ");
                MapTileSpecialEvents.Instance.mapTiles[1][i].tileOwner = playerNumber;
                TileId = i;
                break;
            }
        }

        Debug.Log("who tf " + tileInfo.townId);
        Debug.Log("what be this " + tileInfo.townMoneyLevel + tileInfo.unitLevel + tileInfo.defenseLevel);
        if(ownedTowns.ContainsKey(tileInfo.townId)) { return; }
        if(tileInfo.townId == -1) { return; }

        ownedTowns.Add(tileInfo.townId, TileId);
        playerInfo[PlayerInfo.fame] += NetworkData.Instance.TownInfoDataBase.GetItem[tileInfo.townId].baseFame;
        playerInfo[PlayerInfo.fame] += tileInfo.townMoneyLevel + tileInfo.unitLevel + tileInfo.defenseLevel;

    }
    public void LoseTown(SpecialTileEventHold tileInfo)
    {
        Debug.Log("I should be removed ? ");
        if(tileInfo.townId == -1) { return; }

        ownedTowns.Remove(tileInfo.townId);
        playerInfo[PlayerInfo.fame] -= NetworkData.Instance.TownInfoDataBase.GetItem[tileInfo.townId].baseFame;
        playerInfo[PlayerInfo.fame] -= tileInfo.townMoneyLevel + tileInfo.unitLevel + tileInfo.defenseLevel;
    }
    public void ChangeClass(PlayerClassBase classChangeTo)
    {
        var currentClass = NetworkData.Instance.classDataBase.GetItem[playerClass];
        maxInventorySizes = currentClass.inventorySizes;
        foreach(var attrib in currentClass.stats)
        {
            stats[attrib.attribute] -= attrib.value;
        }
        foreach(var attrib in classChangeTo.stats)
        {
            stats[attrib.attribute] += attrib.value;
        }
        playerClass = NetworkData.Instance.classDataBase.GetId[classChangeTo];
        maxInventorySizes = classChangeTo.inventorySizes;
        for(int i = 0; i < maxInventorySizes.Length; i++)
        {
            NetworkData.Instance.playerInventories[playerNumber][i].MAXSIZE = maxInventorySizes[i];
        }
    }
    public void TeleportPlayer(int targetMap, int targetTile)
    {
        if (MapTileSpecialEvents.Instance.mapTiles[curMap] != null)
          MapTileSpecialEvents.Instance.mapTiles[curMap][curTileId].players.Remove(playerNumber);
    
        this.curTileId = targetTile;
        this.curMap = targetMap;
        foreach (var partyMember in partyMembers)
        {
          
            if(partyMember.boardMovementState == PlayerFollowingStates.WithOwner)
            {
                partyMember.TeleportMember(targetTile, targetMap);
            }
        }


        if (MapTileSpecialEvents.Instance.mapTiles[targetMap] != null)
        MapTileSpecialEvents.Instance.mapTiles[targetMap][targetTile].players.Add(playerNumber);
    }
    public void SetSpawnPoint(int targetMap, int targetTile)
    {
        playerSpawnMap = targetMap;
        playerSpawnTile = targetTile;
    }
}
public enum PlayerInfo
{
    xp,
    level,
    money,
    fame,
    classCd,
}

[System.Serializable]
public class PlayerClassProgress
{
    public int xp = 0;
    public int level = 0;

}
