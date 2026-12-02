using PrimeTween;
using UnityEngine;

public class ConstantRotate : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public float rotationSpeed;
    void Start()
    {
        Tween.Rotation(transform, transform.localEulerAngles + Vector3.up * 360, rotationSpeed, cycles: -1, ease:Ease.Linear, cycleMode:CycleMode.Incremental);        
    }

}
