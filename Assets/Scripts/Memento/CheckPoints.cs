using System.Collections.Generic;
using UnityEngine;

public class CheckPoints
{
    const int MaxPoints = 120;

    List<ParametersChecksPoint> _checkPoints = new List<ParametersChecksPoint>();

    public int Count
    {
        get { return _checkPoints.Count; }
    }

    public void SetPoints(Vector3 scale, float radius, Vector3 position)
    {
        _checkPoints.Add(new ParametersChecksPoint(scale, radius, position));

        if (_checkPoints.Count > MaxPoints)
        {
            _checkPoints.RemoveAt(1);
        }
    }

    public bool HaveReferences()
    {
        return _checkPoints.Count > 0;
    }

    public ParametersChecksPoint GoBack(float minAge = 0f)
    {
        var index = 0;

        for (int i = _checkPoints.Count - 1; i > 0; i--)
        {
            if (Time.time - _checkPoints[i].time >= minAge)
            {
                index = i;
                break;
            }
        }

        _checkPoints.RemoveRange(index + 1, _checkPoints.Count - index - 1);
        return _checkPoints[index];
    }
}
