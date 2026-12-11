using TMPro;
using UnityEngine;

public class TutorialTips : MonoBehaviour
{
    public string[] allTips;
    public TextMeshProUGUI text;
    public int currentTip;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        ClientChecks.Instance.onRoundStart.AddListener(RoundStart);
        gameObject.SetActive(false);
    }

    public void RoundStart()
    {
        if (NetworkData.Instance.IsAllowed()) { gameObject.SetActive(false); }
        else { gameObject.SetActive(true); }

        currentTip = Random.Range(0, allTips.Length);
        text.text = allTips[currentTip];
    }
    public void RandomTip()
    {
        currentTip += 1;
        currentTip %= allTips.Length;
        text.text = allTips[currentTip];
    }
}
