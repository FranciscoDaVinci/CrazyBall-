using System.Collections.Generic;
using UnityEngine;

public class SeeThroughWhenBlocking : MonoBehaviour
{
    [SerializeField] Material seeThrough;
    [SerializeField] float fadeSeconds = 0.3f;

    static readonly int FadeId = Shader.PropertyToID("_Fade");

    readonly List<Renderer> _renderers = new List<Renderer>();
    readonly List<Material[]> _solid = new List<Material[]>();
    readonly List<Material[]> _clear = new List<Material[]>();
    readonly List<MaterialPropertyBlock> _blocks = new List<MaterialPropertyBlock>();
    MovPlayer _ball;
    float _fade;
    bool _usingClear;

    void Awake()
    {
        if (seeThrough == null)
            return;

        foreach (Renderer item in GetComponentsInChildren<Renderer>())
        {
            Material[] solid = item.sharedMaterials;
            Material[] clear = new Material[solid.Length];
            for (int i = 0; i < clear.Length; i++)
                clear[i] = seeThrough;

            _renderers.Add(item);
            _solid.Add(solid);
            _clear.Add(clear);
            _blocks.Add(LookOf(item.sharedMaterial));
        }
    }

    static MaterialPropertyBlock LookOf(Material source)
    {
        var block = new MaterialPropertyBlock();
        if (source == null)
            return block;

        block.SetTexture("_MainTex", source.mainTexture != null ? source.mainTexture : Texture2D.whiteTexture);
        block.SetColor("_Color", source.color);
        block.SetFloat("_Metallic", source.HasProperty("_Metallic") ? source.GetFloat("_Metallic") : 0f);
        block.SetFloat("_Glossiness", source.HasProperty("_Glossiness") ? source.GetFloat("_Glossiness") : 0f);
        return block;
    }

    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null || _renderers.Count == 0)
            return;

        if (_ball == null || !_ball.gameObject.activeInHierarchy)
            _ball = FindObjectOfType<MovPlayer>();

        if (_ball == null)
            return;

        float target = IsBlocking(cam.transform, _ball.transform.position) ? 1f : 0f;
        if (_fade == target)
            return;

        _fade = Mathf.MoveTowards(_fade, target, Time.deltaTime / Mathf.Max(0.01f, fadeSeconds));
        Apply();
    }

    void Apply()
    {
        bool clear = _fade > 0f;
        for (int i = 0; i < _renderers.Count; i++)
        {
            if (clear != _usingClear)
                _renderers[i].sharedMaterials = clear ? _clear[i] : _solid[i];

            if (clear)
                _blocks[i].SetFloat(FadeId, Mathf.SmoothStep(0f, 1f, _fade));

            _renderers[i].SetPropertyBlock(clear ? _blocks[i] : null);
        }
        _usingClear = clear;
    }

    bool IsBlocking(Transform cam, Vector3 ball)
    {
        Bounds bounds = _renderers[0].bounds;
        for (int i = 1; i < _renderers.Count; i++)
            bounds.Encapsulate(_renderers[i].bounds);

        Vector3 forward = cam.forward;
        forward.y = 0f;
        if (Vector3.Dot(bounds.center - ball, forward.normalized) > -0.8f)
            return false;

        Vector3 toBall = ball - cam.position;
        return bounds.IntersectRay(new Ray(cam.position, toBall.normalized), out float distance) && distance < toBall.magnitude;
    }
}
