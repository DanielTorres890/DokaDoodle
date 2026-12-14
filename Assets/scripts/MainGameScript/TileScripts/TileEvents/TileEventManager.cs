using PrimeTween;
using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;

using UnityEngine;
using UnityEngine.UI;

public class TileEventManager : NetworkBehaviour
{
    public static TileEventManager Instance;
    [SerializeField] private GameObject dialogue;
    public int rando;
    public List<GameObject> buttons = new List<GameObject>();
    public DialogueScript dialogueScript;
    public Image background;

    public Transform cam;
    [SerializeField] private float spaceBetweenButtons;
    [SerializeField] private float startButtonY;
    [SerializeField] private float startButtonX;
    [SerializeField] private AudioSource soundSource;

    public List<Action> eventEndQueue;


    // Start is called before the first frame update
    public void Awake()
    {

        if (Instance == null)
            Instance = this;

        dialogueScript = dialogue.GetComponent<DialogueScript>();
        soundSource = GetComponent<AudioSource>();
        eventEndQueue = new List<Action>();
        dialogue.SetActive(true);
        dialogueScript.whoInControl = NetworkData.Instance.currentPlayer;
        dialogueScript.lines = new List<string>(NetworkData.Instance.currentEvent.dialouge);
        dialogueScript.Awake();
        StartCoroutine(completeEvent());

        if (NetworkData.Instance.currentEvent.backgroundMusic)
        {
            BGMManager.instance.PlaySound(NetworkData.Instance.currentEvent.backgroundMusic);
            
        }
        if(background && NetworkData.Instance.currentEvent.background)
        {
            background.sprite = NetworkData.Instance.currentEvent.background;
        }
        if(cam && NetworkData.Instance.currentEvent.environment)
        {
            Instantiate(NetworkData.Instance.currentEvent.environment, cam);
        }

        for (int i = 0; i < NetworkData.Instance.playerSticks.Count; i++)
        {
            NetworkData.Instance.playerSticks[i].transform.position = new Vector3(-1000 + i * 1000, -1000, 1000);
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private IEnumerator completeEvent()
    {
        while (dialogue.activeSelf)
        {
            yield return null;
        }


        NetworkData.Instance.currentEvent.FireEvent();
    }

    public void EndEvent()
    {
       
        dialogue.SetActive(true);
        dialogueScript.startDialogue();
        StartCoroutine(additionalDialogue());
    }
    private IEnumerator additionalDialogue()
    {
        
        while (dialogue.activeSelf)
        {
            yield return null;
        }

        EndQueue();
    }

    public void EndQueue()
    {
        if(eventEndQueue.Count > 0)
        {
            eventEndQueue[0].Invoke();
            eventEndQueue.RemoveAt(0);
        }
        else
        {
            NetworkData.Instance.setNextTurnNum();
            if (IsHost)
            {
                Tween.Delay(0.15f, delegate { SceneChanger.Instance.loadClientScenesServerRpc("MainGameUI"); });
            }
                
        }
    }
    public List<GameObject> createOptions(GameObject button, int num = 2)
    {
        var options = new List<GameObject>();
        for (int i = 0; i < num; i++)
        {
            var temp = Instantiate(button, dialogue.transform.parent);
            
            options.Add(temp);
            temp.transform.localPosition = new Vector3(startButtonX, startButtonY - (spaceBetweenButtons * i));
        }
        return options;
    }
    public void rollRandom(int amount)
    {
        if (!NetworkData.Instance.IsAllowed(NetworkData.Instance.currentPlayer, NetworkManager.Singleton.LocalClientId))
            return;
        RandomSyncRpc(UnityEngine.Random.Range(0, amount));
    }
    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    private void RandomSyncRpc(int num)
    {
        rando = num;
        NetworkData.Instance.currentEvent.RandomPassBack();
    }

    public void DoNothing()
    {
        if (NetworkData.Instance.IsAllowed(NetworkData.Instance.currentPlayer, NetworkManager.Singleton.LocalClientId))
        {
            DoNothingRpc();
        }
    }
    public void DoSomething()
    {
        if (NetworkData.Instance.IsAllowed(NetworkData.Instance.currentPlayer, NetworkManager.Singleton.LocalClientId))
        {
            DoSomethingRpc();
        }
    }
    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    private void DoNothingRpc()
    {
        (NetworkData.Instance.currentEvent as TwoChoiceEvent).doNothing();
        DestroyButtons();
    }
    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Everyone)]
    private void DoSomethingRpc()
    {
        (NetworkData.Instance.currentEvent as TwoChoiceEvent).doSomething();
        DestroyButtons();
    }
   
    private void DestroyButtons()
    {
        for (int i = 0; i < buttons.Count; i++)
        {
            Destroy(buttons[i]);
        }
        buttons.Clear();
    }
}
