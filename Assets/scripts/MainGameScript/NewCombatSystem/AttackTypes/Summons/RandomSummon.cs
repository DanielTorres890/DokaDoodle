using Unity.Netcode;
using UnityEngine;

[CreateAssetMenu(fileName = "New Attack Object", menuName = "Abilities/NonDamage/RandomSummon")]
public class RandomSummon : BaseSummon
{
    //BEFORE U HATE ME U MUST UNDERSTAND THAT IM OVERWRITING IT
    
    public EnemyBase[] possibleSummons;
    public GameObject[] summonFabs;
    public int[] weights;
    public override GameObject WeaponEffect(GameObject caster)
    {
        var attack = Instantiate(startUpPrefab);
        attack.transform.position = caster.transform.position + caster.transform.TransformDirection(offset);
        attack.transform.rotation = caster.transform.rotation;
        attack.transform.localScale = ablitySize;

        return attack;
    }
    public override GameObject WeaponEffect(GameObject caster, float time, Vector3 whereiscaster, Vector3 casterLooking, float chargeDuration, Vector3 origin, Vector3 direction)
    {
        int totalWeight = 0;
        for(int i = 0; i < weights.Length; i++)
        {
            totalWeight += weights[i];
        }
        int randomWeight = Random.Range(0, totalWeight);
        int randomSummonIndex = 0;

        int currentWeight = 0;
        for (int i = 0; i < weights.Length; i++)
        {
            currentWeight += weights[i];
            if (randomWeight < currentWeight)
            {
                randomSummonIndex = i;
                break;
            }
            
        }

        var manager = caster.GetComponent<AbilityManager>();
        GameObject attack = Instantiate(summonFabs[randomSummonIndex]);

        var casterManager = caster.GetComponent<AbilityManager>().stats;
        attack.transform.position = whereiscaster + Quaternion.Euler(casterLooking) * offset;
        Debug.Log("What rotation was I given? " + casterLooking);
        if (!lockRotation)
        {

            attack.transform.localEulerAngles = casterLooking;
        }

        attack.transform.localScale = Mathf.Clamp(ChargeMultiplier(manager.stats, chargeDuration) * (maxChargeSizeBuff - 1) + 1, 1, 99999) * ablitySize;


        var info = attack.GetComponent<AbilityBase>();

        info.owner = caster;
        info.lifespan = lifespan - (time - NetworkManager.Singleton.ServerTime.TimeAsFloat);

        info.chargedDuration = chargeDuration;


        info.ownerStats = casterManager;

        info.attackInfo = this;

        attack.GetComponent<NetworkObject>().Spawn(true);



        if (spawnFx)
        {
            var fx = Instantiate(spawnFx);
            fx.transform.position = caster.transform.position;
            fx.transform.localScale = Mathf.Clamp(ChargeMultiplier(manager.stats, chargeDuration) * (maxChargeSizeBuff - 1) + 1, 1, 99999) * ablitySize;
            fx.transform.rotation = attack.transform.rotation;


            fx.GetComponent<NetworkObject>().Spawn(true);
        }

        manager.RealAttackRpc(caster.GetComponent<NetworkObject>().NetworkManager.RpcTarget.Single(caster.GetComponent<NetworkObject>().OwnerClientId, RpcTargetUse.Temp));
        var childColor = attack.transform.GetComponentInChildren<WeaponColorUpdate>();
        if (childColor)
        {
            childColor.WeaponColor();
        }

        attack.GetComponent<SummonDespawn>().SpawnInRpc(PlayerCombatManager.Instance.EnemyDataBase.GetId[possibleSummons[randomSummonIndex]]);
        return attack;
    }
}
