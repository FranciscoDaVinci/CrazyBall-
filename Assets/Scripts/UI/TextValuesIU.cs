using UnityEngine;
using System;
using TMPro;

public class TextValuesIU : MonoBehaviour
{
    [SerializeField] public TMP_Text[] Texts;
    [SerializeField] public bool inGame;

    int _shownMoney = int.MinValue;
    int _shownLife = int.MinValue;
    int _shownMax = int.MinValue;

    private void Update()
    {
        if (inGame)
        {
            TimeSpan left = LifePlayer.next - DateTime.Now;
            Texts[2].text = left.Seconds.ToString("00");
            if (DateTime.Now > LifePlayer.next)
            {
                Texts[2].text = 0.ToString();
            }

            if (LifePlayer.Lifes != _shownLife || LifePlayer.maxLife != _shownMax)
            {
                SetLife();
            }
        }
        else if (AddsRewarded.Money != _shownMoney)
        {
            SetValue();
        }
    }

    public void SetValue()
    {
        if (Texts == null || Texts.Length < 1 || Texts[0] == null)
        {
            return;
        }

        _shownMoney = AddsRewarded.Money;
        Texts[0].text = ((int)AddsRewarded.Money).ToString();
    }

    public void SetLife()
    {
        if (Texts == null || Texts.Length < 2 || Texts[1] == null)
        {
            return;
        }

        _shownLife = LifePlayer.Lifes;
        _shownMax = LifePlayer.maxLife;
        Texts[1].text = "x" + ((int)LifePlayer.Lifes).ToString() + "/" + ((int)LifePlayer.maxLife).ToString();
    }
}
