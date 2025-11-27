
using System;
using UnityEngine;
using UnityEngine.Playables;

[Serializable]
public class FogBehaviour : PlayableBehaviour
{
    public FogMode TargetFogMode = FogMode.Linear;
    [ColorUsage(false)]public Color TargetFogColor = Color.white;
public float FogStartDistance, FogEndDistance;
public float FogDensity;

    private bool IsLinear => TargetFogMode == FogMode.Linear;
}