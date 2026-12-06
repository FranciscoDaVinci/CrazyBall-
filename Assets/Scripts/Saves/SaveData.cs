using System;
using UnityEngine;

public class SaveData
{

    public int SelectSkinBasic
    {
        get { return MaterialManager.SelectSkinsN; }
        set
        {
            MaterialManager.SelectSkinsN = value;
        }
    }

    public int SelectSkinSpike
    {
        get { return MaterialManager.SelectSkinsS; }
        set
        {
            MaterialManager.SelectSkinsS = value;
        }
    }

    public int SelectSkinBounce
    {
        get { return MaterialManager.SelectSkinsB; }
        set
        {
            MaterialManager.SelectSkinsB = value;
            //Debug.Log(value);
        }
    }

    public int AdsViews
    {
        get { return ValueSkins.buyed; }
        set
        {
            ValueSkins.buyed = value;
        }
    }

    public int Money
    {
        get { return AddsRewarded.Money; }
        set
        {
            AddsRewarded.Money = value;
        }
    }

    public int Lifes
    {
        get { return LifePlayer.Lifes; }
        set
        {
            LifePlayer.Lifes = value;
        }
    }

    public string TimetoAddLife
    {
        get { return LifePlayer.next.Ticks.ToString(); }
        set
        {
            long ticks;
            DateTime parsed;

            if (long.TryParse(value, out ticks) && ticks > 0L && ticks <= DateTime.MaxValue.Ticks)
            {
                LifePlayer.next = new DateTime(ticks);
            }
            else if (DateTime.TryParse(value, out parsed))
            {
                LifePlayer.next = parsed;
            }
            else
            {
                LifePlayer.next = default(DateTime);
            }
        }
    }


    /*public SaveData()
    {
        name = "default";
        level = 0;
        currency = 0;
    }*/
}
