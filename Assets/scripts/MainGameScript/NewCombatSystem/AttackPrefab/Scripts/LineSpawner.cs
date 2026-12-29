using PrimeTween;
using System.Linq;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

public class LineSpawner : NonDamage
{

    public int spawnedBursts;

    public bool instaSpawn = false;
    private bool spawned = false;

    private int direction = 1;


    public override void AbilityAction()
    {
        if (!IsServer) { return; }
        lifetimer += Time.deltaTime;

        var burstInfo = (attackInfo as LineAttack);
        while ((lifetimer > burstInfo.interval || (instaSpawn && !spawned)) && burstInfo.totalBursts > spawnedBursts)
        {
            spawned = true;

            for (int i = 0; i < burstInfo.attacksPerBurst; i++)
            {
                //I KNOW THIS LOOKS NOOBY BUT ITS BC C# MAKES A REFERENCE TO i AND IF YOU TRY PASSING IT IN DELEGATE IT WILL PASS THE VALUE AFTER THE LOOP HAS TERMINATED (which is usually 0)
                int fricku = i;

                Tween.Delay(i * burstInfo.intervalIndividual, delegate
                {
                    var individual = prepareObj(fricku, gameObject.transform.position + owner.transform.TransformDirection(burstInfo.attackOffset), burstInfo.distanceBetweenSpawns * fricku, transform.rotation.eulerAngles);

                    if (individual.TryGetComponent(out Rigidbody body) && burstInfo.attackInfo is MDefault)
                    {
                        body.linearVelocity = body.transform.forward * (burstInfo.attackInfo as MDefault).speed;
                    }

                    if (burstInfo.individualAttackSound)
                        individual.GetComponent<AttackSoundPlayer>().PlaySoundRpc(NetworkData.Instance.audioDataBase.GetId[burstInfo.individualAttackSound]);

                });
                
            }
            

            lifetimer -= burstInfo.interval;
            spawnedBursts += 1;

            transform.Rotate(Vector3.up * burstInfo.intervalRotation * direction);

        }

        if (spawnedBursts * burstInfo.interval + lifetimer > lifespan)
        {
            Destroy(gameObject);
        }

    }
    private GameObject prepareObj(int i, Vector3 spawnPos, float radius, Vector3 rotationAngles)
    {
        var burstInfo = (attackInfo as LineAttack);
        //var individual = Instantiate(burstInfo.individualAttack);
        var individual = burstInfo.attackInfo.WeaponEffect(owner, Time.time, spawnPos, owner.transform.eulerAngles, chargedDuration, owner.transform.position, owner.transform.forward);

        if (attackInfo.parentToPlayer)
        {
            individual.GetComponent<NetworkObject>().TrySetParent(transform);

        }

        individual.transform.localEulerAngles = rotationAngles;
        individual.transform.GetComponent<NetworkTransform>().Teleport(spawnPos + individual.transform.forward * radius, Quaternion.Euler(rotationAngles), individual.transform.localScale);

        var cash = individual.GetComponent<AbilityBase>();
        cash.owner = owner;
        cash.ownerStats = ownerStats;
        cash.attackInfo = burstInfo.attackInfo;
        cash.lifespan = burstInfo.attackInfo.lifespan;
        cash.chargedDuration = chargedDuration;
        individual.transform.localScale = cash.attackInfo.ablitySize;
        return individual;
    }
}
