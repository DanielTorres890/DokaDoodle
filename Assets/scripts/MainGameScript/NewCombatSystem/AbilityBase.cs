using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.VisualScripting;
using UnityEngine;

public abstract class AbilityBase : NetworkBehaviour
{
    public GameObject owner;
    public AttackBase attackInfo;

    public EntityStats ownerStats;
    public AttackTypes attackType;

    public float lifespan;
    [DoNotSerialize] public float lifetimer;
    public float chargedDuration;

    public bool destroyOnWallCollide;

    public GameObject hitGameObject;


    public bool stickInOpponent = false;

    private bool weaponsHot = true; //whether its still an active hitbox
    private List<GameObject> hitEntities = new List<GameObject>();
    private List<AbilityManager> targetsInRange = new List<AbilityManager>();

    [Tooltip("Whether the attack should keep damaging things in range")]
    public bool continuousDamage;
    public float damageFrequency;
    private float damageTimer = 0;
    private Vector3 previousEulers;
    
    private void Awake()
    {
        lifetimer = 0f;



    }
    public override void OnNetworkSpawn()
    {
        if (!IsServer) { return; }
        NewCombatManager.instance.onCombatEnd.AddListener(delegate { Destroy(gameObject); });
        if (attackInfo.parentToPlayer)
        {

            previousEulers = transform.eulerAngles;
            Debug.Log("Which eulers did i pick up here? " + previousEulers);
            Debug.Log("What position did i grab? " + transform.position);
            NetworkObject.TrySetParent(owner);
        }
            

    }
    public virtual void Update()
    {
        AbilityAction();
    }
    public virtual void OnHit()
    {

        if (hitGameObject)
        {

            var fx = Instantiate(hitGameObject);
            fx.transform.position = transform.position;
            fx.transform.localScale = transform.localScale;
            fx.GetComponent<NetworkObject>().Spawn();
            
            if(hitEntities.Count > 0)
            {
               
                fx.transform.position = hitEntities[0].transform.position;
            }
        }
        //if (!stickInOpponent) { Destroy(gameObject); }


    }
    public int DamageCalculator(EntityStats defender)
    {
        float totalDamge = attackInfo.baseDamage;

        foreach (var offense in attackInfo.multipliers)
        {

            totalDamge += offense.mult * ownerStats.postStatusStats[offense.attribute];
        }
        foreach (var defense in attackInfo.defenseMult)
        {
            totalDamge -= defense.mult * defender.postStatusStats[defense.attribute];
        }


        totalDamge *= (1 - defender.postStatusDmgReduction[attackType] / 100f);

        totalDamge *= Mathf.Clamp(attackInfo.ChargeMultiplier(ownerStats, chargedDuration) * (attackInfo.maxChargeAtkBuff - 1) + 1, 1, 99999);
        if (totalDamge < 0)
            return 0;
        else
            return Mathf.RoundToInt(totalDamge);

    }
    public virtual void OnTriggerEnter(Collider other)
    {

        if (!IsServer || other.gameObject == owner) { return; }
        if (!weaponsHot) { return; }

        bool isEntity = false;

        if (other.gameObject.TryGetComponent(out AbilityManager hitby))
        {

            isEntity = true;
            if (NewCombatManager.instance && NewCombatManager.instance.fightOver) { return; }

            if (hitby.stats.loyaltyTags.Intersect(ownerStats.loyaltyTags).Any())
            {
                return;
            }

            if (hitEntities.Contains(other.gameObject)) { return; }


            hitEntities.Add(other.gameObject);
            
            targetsInRange.Add(hitby);
            

            int entityIndex = NewCombatManager.instance.allCombatants.IndexOf(owner.GetComponent<AbilityManager>());
            int randomNum = Random.Range(0, 101);
            bool wasCrit = randomNum <= owner.GetComponent<AbilityManager>().stats.CritChance();
            
            hitby.ImHitRpc(DamageCalculator(hitby.stats), entityIndex, randomNum);

            int[] buffIds = new int[attackInfo.onHitEffects.Length];
            for (int i = 0; i < attackInfo.onHitEffects.Length; i++)
            {
                buffIds[i] = NetworkData.Instance.buffDataBase.GetId[attackInfo.onHitEffects[i]];
            }
            hitby.IGainedBuffRpc(buffIds, entityIndex);
            

            if (attackInfo.onHitSound && !wasCrit)
            {
                if (ownerStats is playerData)
                    PlayHitSoundRpc(NetworkData.Instance.audioDataBase.GetId[attackInfo.onHitSound], RpcTarget.Single((ulong)NetworkData.Instance.PlayerNumToClientId((ownerStats as playerData).playerNumber), RpcTargetUse.Temp));

            }
            else if (attackInfo.onCritSound && wasCrit)
            {
                if(ownerStats is playerData)
                    PlayHitSoundRpc(NetworkData.Instance.audioDataBase.GetId[attackInfo.onCritSound], RpcTarget.Single((ulong)NetworkData.Instance.PlayerNumToClientId((ownerStats as playerData).playerNumber), RpcTargetUse.Temp));

            }
            else
            {
                Debug.LogWarning(attackInfo.attackName + " Does not contain a hit SFX if you even care.... \nor this ability prefab doesn't contain an AudioSource");
            }
        }
        if (isEntity || destroyOnWallCollide)
        {
            if (stickInOpponent)
            {
                StartCoroutine(delay());
                NetworkObject networkedPart = GetComponent<NetworkObject>();
                networkedPart.TrySetParent(other.transform);

                if (networkedPart.TryGetComponent(out NetworkTransform component))
                {
                    component.enabled = false;
                }
                weaponsHot = false;
            }
            OnHit();
        }

    }
    
    public virtual void OnTriggerExit(Collider other)
    {
        if (!IsServer || other.gameObject == owner) { return; }
        if (!weaponsHot) { return; }

       

        if (other.gameObject.TryGetComponent(out AbilityManager hitby))
        {
         
            targetsInRange.Remove(hitby);
        }
    }
    [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Owner)]
    private void PlayHitSoundRpc(int soundId, RpcParams rpcsend)
    {

        SFXManager.Instance.PlaySFXSeperate(NetworkData.Instance.audioDataBase.GetItem[soundId]);

    }

    public virtual void AbilityAction()
    {
        if (!IsServer) { return; }
        if (lifespan < lifetimer)
        {
            Destroy(gameObject);

        }
        if (attackInfo.parentToPlayer)
        {
            transform.eulerAngles = previousEulers;
        }
        lifetimer += Time.deltaTime;

        if(!continuousDamage) { return; }
        damageTimer += Time.deltaTime;
        if (damageTimer > damageFrequency)
        {
            damageTimer = 0;
            HitAllTargets();
        }
    }

    private IEnumerator delay()
    {
        yield return new WaitForSeconds(.15f);
        GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
    }

    private void HitAllTargets()
    {
        foreach (var target in targetsInRange)
        {
           
            
            int entityIndex = NewCombatManager.instance.allCombatants.IndexOf(owner.GetComponent<AbilityManager>());
            target.ImHitRpc(DamageCalculator(target.stats), entityIndex, Random.Range(0, 101));
            int[] buffIds = new int[attackInfo.onHitEffects.Length];
            for (int i = 0; i < attackInfo.onHitEffects.Length; i++)
            {
                buffIds[i] = NetworkData.Instance.buffDataBase.GetId[attackInfo.onHitEffects[i]];
            }
            target.IGainedBuffRpc(buffIds, entityIndex);
            if (attackInfo.onHitSound)
            {
                if (ownerStats is playerData)
                    PlayHitSoundRpc(NetworkData.Instance.audioDataBase.GetId[attackInfo.onHitSound], RpcTarget.Single((ulong)NetworkData.Instance.PlayerNumToClientId((ownerStats as playerData).playerNumber), RpcTargetUse.Temp));

            }
            else
            {
                Debug.LogWarning(attackInfo.attackName + " Does not contain a hit SFX if you even care.... \nor this ability prefab doesn't contain an AudioSource");
            }
        }
    }

}
public enum AttackTypes
{
    Physical,
    Magic,

}