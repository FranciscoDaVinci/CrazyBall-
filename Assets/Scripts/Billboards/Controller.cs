using System.Collections;
using TMPro;
using UnityEngine;

public class Controller : MonoBehaviour
{
    public ParedInput paredScript;
    public ParedInput2 paredScript2;
    public View viewScript;
    const int WinReward = 3;
    const float VictoryDelay = 0.6f;

    bool _winHandled;

    void Start()
    {
        // Carteles solo en su zona; nunca al arrancar el nivel.
        SetHint(0, false);
        SetHint(1, false);
        SetHint(2, false);
    }

    public void WallOn1()
    {
        SetHint(0, true);
    }

    public void WallOff1()
    {
        SetHint(0, false);
    }

    public void WallOn2()
    {
        SetHint(1, true);
    }

    public void WallOff2()
    {
        SetHint(1, false);
    }

    public void Win()
    {
        if (_winHandled)
        {
            return;
        }

        _winHandled = true;
        AddsRewarded.AddMoney(WinReward);
        StartCoroutine(ShowVictory());
    }

    IEnumerator ShowVictory()
    {
        yield return new WaitForSecondsRealtime(VictoryDelay);

        SetHint(2, true);
        ShowReward();
        Time.timeScale = 0;
    }

    void ShowReward()
    {
        if (viewScript == null || viewScript.Billboards == null || viewScript.Billboards.Length < 3 || viewScript.Billboards[2] == null)
            return;

        foreach (TMP_Text text in viewScript.Billboards[2].GetComponentsInChildren<TMP_Text>(true))
        {
            if (text.name == "Subtitle")
                text.text = "+" + WinReward + " monedas";
        }
    }

    public void NotWinYet()
    {
        SetHint(2, false);
    }

    void SetHint(int index, bool on)
    {
        if (viewScript == null || viewScript.Billboards == null)
            return;
        if (index < 0 || index >= viewScript.Billboards.Length)
            return;
        var go = viewScript.Billboards[index];
        if (go == null)
            return;
        if (go.activeSelf != on)
            go.SetActive(on);
    }
}
