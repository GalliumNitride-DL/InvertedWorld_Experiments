using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;

public class IceObstacleP3 : MonoBehaviour
{
    [SerializeField] PlayableDirector referencePlayableDirector;
    [SerializeField] public int appearTime; //in frames, 60fps
    [SerializeField]
    [ColorUsage(true, true)]
    private Color emissionColor;
    [SerializeField] private Color baseColor;
    [SerializeField] private AnimationCurve alphaCurve;
    [SerializeField] private AnimationCurve emissionCurve; //for a standard shader's emission property

    private const float alphaDuration = 1f; //in seconds
    private const float emissionDuration = 0.25f; //in seconds
    private float animationDuration => Mathf.Max(alphaDuration, emissionDuration);

    private MaterialPropertyBlock propBlock;
    bool isPlaying = false;

    bool isReset = true;

    private new Renderer renderer;

    private void OnEnable()
    {
        renderer = GetComponent<Renderer>();
        propBlock = new MaterialPropertyBlock();
        // Initialize to keyframe 0
        renderer.GetPropertyBlock(propBlock);
        propBlock.SetColor("_Color", new Color(baseColor.r, baseColor.g, baseColor.b, alphaCurve.Evaluate(0f)));
        propBlock.SetColor("_EmissionColor", emissionColor * emissionCurve.Evaluate(0f));
        renderer.SetPropertyBlock(propBlock);
        renderer.enabled = alphaCurve.Evaluate(0f) > float.Epsilon;
    }

    private void Update()
    {
        var startTime = (float)appearTime / 60f;
        var timeSinceStart = (float)(referencePlayableDirector.time - startTime);

        if (!isReset && timeSinceStart < 0f)
        {
            // Reset to initial state
            renderer.GetPropertyBlock(propBlock);
            propBlock.SetColor("_Color", new Color(baseColor.r, baseColor.g, baseColor.b, alphaCurve.Evaluate(0f)));
            propBlock.SetColor("_EmissionColor", emissionColor * emissionCurve.Evaluate(0f));
            renderer.SetPropertyBlock(propBlock);
            renderer.enabled = alphaCurve.Evaluate(0f) > float.Epsilon;
            isReset = true;
            return;
        }
        else if (isReset && timeSinceStart >= 0f)
        {
            isReset = false;
        }

        if (timeSinceStart >= 0f && timeSinceStart <= animationDuration)
        {
            isPlaying = true;
            float normalizedTime1 = Mathf.Clamp01(timeSinceStart / alphaDuration);
            float normalizedTime2 = Mathf.Clamp01(timeSinceStart / emissionDuration);

            var alpha = alphaCurve.Evaluate(normalizedTime1);
            Color baseColorWithAlpha = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);

            // Update via property block
            renderer.GetPropertyBlock(propBlock);
            propBlock.SetColor("_Color", baseColorWithAlpha);
            propBlock.SetColor("_EmissionColor", emissionColor * emissionCurve.Evaluate(normalizedTime2));
            renderer.SetPropertyBlock(propBlock);
            renderer.enabled = alpha > float.Epsilon;
        }
        else if (isPlaying)
        {
            // Ensure final state is set
            renderer.GetPropertyBlock(propBlock);
            propBlock.SetColor("_Color", new Color(baseColor.r, baseColor.g, baseColor.b, alphaCurve.Evaluate(1f)));
            propBlock.SetColor("_EmissionColor", emissionColor * emissionCurve.Evaluate(1f));
            renderer.SetPropertyBlock(propBlock);
            renderer.enabled = alphaCurve.Evaluate(1f) > float.Epsilon;
            isPlaying = false;
        }

    }
}
