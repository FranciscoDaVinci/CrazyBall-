using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class References : MonoBehaviour
{
    public SaveCheckPoints[] references;

    readonly CheckPoints _history = new CheckPoints();

    public CheckPoints History
    {
        get { return _history; }
    }

    void Awake()
    {
        GameRespawn.ResetSceneState();
    }

    public void Start()
    {
        StartCoroutine(CorSave());
    }


    public void LoadRef()
    {
        foreach (var reference in references)
        {
            if (reference.isActiveAndEnabled)
                reference.Load();
        }
    }

    IEnumerator CorSave()
    {
        while (true)
        {
            foreach (var reference in references)
            {
                if (reference.isActiveAndEnabled)
                {
                    reference.Save();
                    break;
                }
            }
            yield return new WaitForSeconds(1f);
        }
    }
}
