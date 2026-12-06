using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class SaveManager : MonoBehaviour
{
    SaveData saveData;
    [SerializeField] SavePPrefs savePPrefs;
    [SerializeField] bool createDeleteButton = true;

    void Start()
    {
        saveData = new SaveData();

        if (createDeleteButton)
        {
            StartCoroutine(EnsureDeleteDataButtonRoutine());
        }
    }

    public void ButtonPlayerPrefSave()
    {
        savePPrefs.Save(saveData);
    }

    public void ButtonPlayerPrefLoad()
    {
        saveData = savePPrefs.Load();
    }

    public void ConfirmDeleteSaveData()
    {
        ConfirmationManager.Show(
            "¿Borrar todos los datos de juego? Esta acción no se puede deshacer.",
            DeleteSaveData);
    }

    public void DeleteSaveData()
    {
        savePPrefs.ClearAll();
        saveData = new SaveData();

        MaterialManager.SelectSkinsN = 0;
        MaterialManager.SelectSkinsS = 0;
        MaterialManager.SelectSkinsB = 0;
        ValueSkins.buyed = 0;
        AddsRewarded.Money = 0;

        var lifePlayer = FindObjectOfType<LifePlayer>();
        var maxLives = lifePlayer != null ? lifePlayer.maxLifeValue : 5;
        LifePlayer.Lifes = maxLives;
        LifePlayer.next = DateTime.Now;

        var matManager = FindObjectOfType<MaterialManager>();
        if (matManager != null)
        {
            matManager.SkinSelectorNormal(0);
            matManager.SkinSelectorSpike(0);
            matManager.SkinSelectorBounce(0);
        }

        var textValues = FindObjectOfType<TextValuesIU>();
        if (textValues != null)
        {
            textValues.SetValue();
            textValues.SetLife();
        }

        Debug.Log("Datos de juego borrados");

        SceneLoadManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    IEnumerator EnsureDeleteDataButtonRoutine()
    {
        // Menu Options es prefab (a veces inactivo): reintentar unos frames.
        for (int i = 0; i < 30; i++)
        {
            if (CreateDeleteDataButton())
            {
                yield break;
            }

            yield return null;
        }
    }

    bool CreateDeleteDataButton()
    {
        var optionsPanel = FindGameObjectByName("Menu Options");
        if (optionsPanel == null)
        {
            return false;
        }

        var existing = optionsPanel.transform.Find("DeleteData");
        if (existing != null)
        {
            return true;
        }

        var skin = RuntimeUiSprites.Load();

        var buttonGO = new GameObject("DeleteData");
        buttonGO.transform.SetParent(optionsPanel.transform, false);
        buttonGO.layer = optionsPanel.layer;

        var rect = buttonGO.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 36f);
        rect.sizeDelta = new Vector2(360f, 96f);
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;

        var image = buttonGO.AddComponent<Image>();
        if (skin != null && skin.noButton != null)
        {
            image.sprite = skin.noButton;
            image.color = Color.white;
            image.preserveAspect = true;
        }
        else
        {
            image.color = new Color(0.7f, 0.15f, 0.15f, 1f);
        }

        var button = buttonGO.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(ConfirmDeleteSaveData);

        var textGO = new GameObject("Text");
        textGO.transform.SetParent(buttonGO.transform, false);

        var textRect = textGO.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        var label = textGO.AddComponent<TextMeshProUGUI>();
        label.text = "Borrar datos";
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = 28f;
        label.color = Color.white;
        label.raycastTarget = false;

        return true;
    }

    static GameObject FindGameObjectByName(string objectName)
    {
        var transforms = Resources.FindObjectsOfTypeAll<Transform>();
        foreach (var t in transforms)
        {
            if (t == null || t.name != objectName)
            {
                continue;
            }

            if (t.hideFlags != HideFlags.None)
            {
                continue;
            }

            if (!t.gameObject.scene.IsValid())
            {
                continue;
            }

            return t.gameObject;
        }

        return null;
    }
}
