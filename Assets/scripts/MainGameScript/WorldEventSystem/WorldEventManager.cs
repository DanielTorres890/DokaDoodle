using System.Collections.Generic;
using Unity.Netcode;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;

public class WorldEventManager : NetworkBehaviour, IDataPersistance
{
    public WorldEventDataBase worldDatabase;


    public WorldAndWeight[] randomEvents;
    public WorldEventBase[] questEvents;


    [DoNotSerialize] public List<WorldEventBase> eventsToActivate = new List<WorldEventBase>(); //the reason this is like this is bc an event won't just activate right away,
    public List<WorldEventWrapper> activeWorldEvents = new List<WorldEventWrapper>();
    [DoNotSerialize] public List<WorldEventBase> eventsToDeactivate = new List<WorldEventBase>();

    public List<WorldEventBase> completeWorldEvents = new List<WorldEventBase>();

    public List<EncounterAndWeight> globalEncounterTable = new List<EncounterAndWeight>();
    
    public static WorldEventManager Instance;

    public UnityEvent onDayChange; //once again im not a huge fan but better than some alternatives
    public int turns;
    public int days;
    public int weeks;

    public int daysPerWeek;
    public bool playedTurn = false; //im a bum so im sticking duct tape to fix this


    public CutSceneInfo currentCutscene;
    public AudioClip roundStartClip;

    [DoNotSerialize] public string[] daysOfTheWeek =  {"Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" };

    private void Awake()
    {

        Instance = this;


    }
    void Start()
    {
        
    }
    //public override void OnNetworkSpawn()
    //{
    //    NetworkManager.Singleton.OnClientDisconnectCallback += destroyself;
    //}

    //private void destroyself(ulong id)
    //{
    //    if (id != 0 && NetworkData.Instance.IsHost) { return; }
    //    NetworkManager.Singleton.OnClientDisconnectCallback -= destroyself;
    //    Destroy(gameObject);
    //}
    // Update is called once per frame
    void Update()
    {
        
    }
    public void ProgressDay()
    {
        foreach(var events in activeWorldEvents)
        {
            if (worldDatabase.GetItem[events.eventId].Condition(events.turnsPassed))
            {
                //not a fan but this should force events to end sooner 
                events.Progress();
            }
        }
        if(!playedTurn) 
        {
            if (IsHost && (eventsToActivate.Count > 0 || eventsToDeactivate.Count > 0))
            {
                ClientChecks.Instance.WorldEventRpc(Random.Range(0, 100));
            }
            else if (IsHost)
            {
                NoEventRpc(); //idk if this is the only way but the sphaghetti is starting to get real
            }
            else
            {
                ClientChecks.Instance.TurnStartChecks();
            }
            return;
        }

        playedTurn = false;
        turns++;
        foreach (var events in activeWorldEvents)
        {
            events.Progress();
        }

        if (turns >= NetworkData.Instance.maxPlayers)
        {
            
            days += 1;
            onDayChange.Invoke();
            turns = 0;
            foreach (var qEvent in questEvents)
            {
                if (qEvent.MainQuestCondition != null && qEvent.MainQuestCondition.CanBeginQuest() && !AlreadyActive(qEvent) && !AlreadyComplete(qEvent))
                {
                    //protect against potential desync
                    if(IsHost)
                    AddEventRpc(worldDatabase.GetId[qEvent]);
                   
                }

            }

        }

        
        

        if (days >= daysPerWeek)
        {
            days = 0;
            weeks++;
      
           

            
            //i feel like theres a way to do weekly money gain with events (like on week change) vs this but im not sure since events
            //are kinda preplanned? maybe the special tile event hold could have the function/subscribe here but id need to think more
            
            if (IsHost && Random.Range(90,100) > 50 && eventsToActivate.Count <= 0)
            {
                int totalWeight = 0;
                foreach(var weighted in randomEvents)
                {
                    if(weighted.worldEvent.MainQuestCondition == null || weighted.worldEvent.MainQuestCondition.CanBeginQuest())
                    totalWeight += weighted.weight;

                }
                
                int randomWeight = Random.Range(0, totalWeight);
                int currentWeight = 0;
                foreach(var weighted in randomEvents)
                {
                    if(weighted.worldEvent.MainQuestCondition && !weighted.worldEvent.MainQuestCondition.CanBeginQuest()) { continue; }

                    currentWeight += weighted.weight;
                    if(randomWeight < currentWeight)
                    {
                        AddEventRpc(worldDatabase.GetId[weighted.worldEvent]);
                        break;
                    }

                }
                //AddEventRpc(worldDatabase.GetId[randomEvents[Random.Range(0, randomEvents.Length)]]);
            }
        }

        if (IsHost && (eventsToActivate.Count > 0 || eventsToDeactivate.Count > 0))
        {
            ClientChecks.Instance.WorldEventRpc(Random.Range(0, 100));
        }
        else if (IsHost)
        {
            NoEventRpc(); //idk if this is the only way but the sphaghetti is starting to get real
        }
        
    }

    
    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    public void AddEventRpc(int eventId)
    {

        if (AlreadyActive(worldDatabase.GetItem[eventId])) { return; }
        
        eventsToActivate.Add(worldDatabase.GetItem[eventId]);      
        
    }
    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    private void NoEventRpc()
    {

        ClientChecks.Instance.TurnStartChecks();
    }



    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    public void SyncFinishCutsceneRpc(int eventId)
    {
        currentCutscene = worldDatabase.GetItem[eventId].finishCutscene;
        if(IsHost) { SceneChanger.Instance.loadClientScenesServerRpc("Cutscene Scene"); }
    }
    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    public void SyncStartCutsceneRpc(int eventId)
    {
      
        currentCutscene = worldDatabase.GetItem[eventId].startCutscene;
        if (IsHost) { SceneChanger.Instance.loadClientScenesServerRpc(currentCutscene.cutsceneSceneName); }
    }
    private bool AlreadyActive(WorldEventBase eventToCheck)
    {
        
        foreach (var eventWrapper in activeWorldEvents)
        {
            if (eventWrapper.eventId == worldDatabase.GetId[eventToCheck]) { return true; }
        }

        return false;
    }

    private bool AlreadyComplete(WorldEventBase eventToCheck)
    {
        foreach (var completeEvent in completeWorldEvents)
        {
            if (completeEvent == eventToCheck) { return true; }
        }

        return false;

    }



    public void LoadData(GameData data)
    {
        activeWorldEvents = data.worldEvents;
        turns = data.turns;
        days = data.days;
        weeks = data.weeks;

        foreach(var id in data.completedEvents)
        {
            completeWorldEvents.Add(worldDatabase.GetItem[id]);
            
        }
        foreach(var id in data.globalEncounterIds)
        {
            globalEncounterTable = new List<EncounterAndWeight>(data.globalEncounterIds);   
        }
        
    }

    public void SaveData(ref GameData data)
    {
        data.worldEvents = activeWorldEvents;
        data.turns = turns;
        data.days = days;
        data.weeks = weeks;

        foreach(var completedEvent in completeWorldEvents)
        {
            data.completedEvents.Add(worldDatabase.GetId[completedEvent]);
        }
        foreach(var encounter in globalEncounterTable)
        {
            data.globalEncounterIds = globalEncounterTable;
        }
    }


}
[System.Serializable]
public class WorldAndWeight
{
    public WorldEventBase worldEvent;
    public int weight;

}
[System.Serializable]
public class EncounterAndWeight
{
    public EncounterAndWeight(EncounterWrapper info)
    {
        encounterId = PlayerCombatManager.Instance.EnemyEncounterDataBase.GetId[info.encounter];
        weight = info.weight;
    }
    public EncounterAndWeight()
    {

    }
    public int encounterId;
    public int weight;
}
