using UnityEngine;
using UnityEngine.UI;

public class onClickSFX : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public AudioClip clickClip;
    public float sfxRange = .2f;
    void Start()
    {
        var audio = GetComponent<AudioSource>();
        GetComponent<Button>().onClick.AddListener(delegate
        {
            SFXManager.Instance.PlaySFXSeperate(clickClip, Random.Range(1-sfxRange, 1+sfxRange));
        });
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
