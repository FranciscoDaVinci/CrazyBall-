using System.Collections.Generic;
using UnityEngine;

public class HideWhenPassed : MonoBehaviour
{
    [SerializeField] float hideDistance = 13f;

    readonly List<Renderer> _renderers = new List<Renderer>();
    bool _hidden;

    void Awake()
    {
        foreach (Renderer item in GetComponentsInChildren<Renderer>())
        {
            if (item.enabled)
                _renderers.Add(item);
        }
    }

    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null)
            return;

        Vector3 forward = cam.transform.forward;
        forward.y = 0f;
        bool hide = Vector3.Dot(transform.position - cam.transform.position, forward.normalized) < hideDistance;

        if (hide == _hidden)
            return;

        _hidden = hide;
        foreach (Renderer item in _renderers)
            item.enabled = !hide;
    }
}
