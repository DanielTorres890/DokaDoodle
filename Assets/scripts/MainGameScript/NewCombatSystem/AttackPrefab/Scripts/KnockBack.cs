using System.Linq;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

public class KnockBack : RangedAbility
{
    [Tooltip("Relative to the ability or caster")]
    public Vector3 knockbackDirection;

    [Tooltip("True = knocksback towards owner, False = knockback towards the ability")]
    public bool towardsOwner = false;
    public override void OnTriggerEnter(Collider other)
    {
        if (!IsServer || other.gameObject == owner) { return; }
        base.OnTriggerEnter(other);

        bool isEntity = false;
        if (other.gameObject.TryGetComponent(out AbilityManager hitby))
        {

            isEntity = true;
            if (NewCombatManager.instance && NewCombatManager.instance.fightOver) { return; }

            if (hitby.stats.loyaltyTags.Intersect(ownerStats.loyaltyTags).Any())
            {
                return;
            }
            if (isEntity)
            {
                
                Vector3 relativeKnockback = Vector3.zero;
                if(!towardsOwner)
                {
                    Quaternion oldRotation = transform.rotation;
                    transform.LookAt(other.transform);
                    relativeKnockback = transform.TransformDirection(knockbackDirection);
                    transform.rotation = oldRotation;
                }
                else
                {
                    Quaternion oldRotation = owner.transform.rotation;
                    owner.transform.LookAt(other.transform);
                    relativeKnockback = owner.transform.TransformDirection(knockbackDirection);
                    owner.transform.rotation = oldRotation;
                }
                     
                GetKnockedBackRpc(relativeKnockback, hitby, RpcTarget.Single(other.transform.GetComponent<NetworkObject>().OwnerClientId, RpcTargetUse.Temp));
            }
        }
        

    }
    [Rpc(SendTo.SpecifiedInParams)]

    public void GetKnockedBackRpc(Vector3 knockBack,NetworkBehaviourReference reference, RpcParams rpcStuff)
    {
        if(reference.TryGet(out AbilityManager entity))
        {
            var rigid = entity.GetComponent<Rigidbody>();
            rigid.isKinematic = false;
            rigid.linearVelocity = Vector3.zero;
            rigid.AddForce(knockBack, ForceMode.Impulse);
            
            Debug.Log("Am i getting knocked back? " + knockBack);
        }
    }

}
