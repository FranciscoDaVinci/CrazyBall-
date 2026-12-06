using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SkinCardView : MonoBehaviour
{
    [SerializeField] ValueSkins skin;
    [SerializeField] Image card;
    [SerializeField] Image plate;
    [SerializeField] Sprite lockedPlate;
    [SerializeField] Sprite ownedPlate;
    [SerializeField] Sprite equippedPlate;
    [SerializeField] Color ownedCardColor = Color.white;
    [SerializeField] Color equippedCardColor = new Color(0.72f, 1f, 0.78f, 1f);
    [SerializeField] string ownedText = "Obtenido";
    [SerializeField] string equippedText = "Equipado";

    void OnEnable()
    {
        ValueSkins.Changed += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        ValueSkins.Changed -= Refresh;
    }

    public void Refresh()
    {
        if (skin == null)
        {
            return;
        }

        var owned = skin.IsOwned;
        var equipped = owned && skin.IsEquipped;

        if (skin.Obtained != null)
        {
            skin.Obtained.SetActive(owned);
            var label = skin.Obtained.GetComponent<TMP_Text>();
            if (label != null)
            {
                label.text = equipped ? equippedText : ownedText;
            }
        }

        for (int i = 0; i < skin.NotObtained.Length; i++)
        {
            if (skin.NotObtained[i] != null)
            {
                skin.NotObtained[i].SetActive(!owned);
            }
        }

        if (plate != null)
        {
            plate.sprite = equipped ? equippedPlate : (owned ? ownedPlate : lockedPlate);
            var height = plate.rectTransform.rect.height;
            if (plate.sprite != null && height > 0f)
            {
                plate.pixelsPerUnitMultiplier = plate.sprite.rect.height / height;
            }
        }

        if (card != null)
        {
            card.color = equipped ? equippedCardColor : ownedCardColor;
        }
    }
}
