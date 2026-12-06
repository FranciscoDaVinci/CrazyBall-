using TMPro;
using UnityEngine;

public class ShopCoinsView : MonoBehaviour
{
    [SerializeField] TMP_Text label;
    [SerializeField] string prefix = "Monedas: ";

    int _shown = int.MinValue;

    void OnEnable()
    {
        _shown = int.MinValue;
        Refresh();
    }

    void Update()
    {
        Refresh();
    }

    void Refresh()
    {
        var money = (int)AddsRewarded.Money;
        if (money == _shown || label == null)
        {
            return;
        }

        _shown = money;
        label.text = prefix + money;
    }
}
