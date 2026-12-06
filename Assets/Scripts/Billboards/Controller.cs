using UnityEngine;

public class Controller : MonoBehaviour
{
    public ParedInput paredScript;
    public ParedInput2 paredScript2;
    public View viewScript;
    const int WinReward = 3;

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

        ConfirmationManager.Show(
            "¿Reclamar la recompensa del nivel? (+" + WinReward + " monedas)",
            ApplyWin);
    }

    void ApplyWin()
    {
        _winHandled = true;
        AddsRewarded.AddMoney(WinReward);
        RewardToast.Show("¡Nivel completado! +" + WinReward + " monedas");
        SetHint(2, true);
        Time.timeScale = 0;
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
