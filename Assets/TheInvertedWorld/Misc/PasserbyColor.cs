using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PasserbyColor : MonoBehaviour
{
    // Random set color from gradient on intialization
    private static Dictionary<int, Gradient> gradientCache = new Dictionary<int, Gradient>();
    public int preset = 0;

    private void Start()
    {
        if (!gradientCache.ContainsKey(preset))
        {
            gradientCache[preset] = InitGradient();
        }

        // set color to material property block, set for standard shader's color
        var renderer = GetComponent<Renderer>();
        var block = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(block);
        float t = Random.Range(0f, 1f);
        Color color = gradientCache[preset].Evaluate(t);
        
        if (preset != 0)
        {
            // give a 1/4 probability to have 20% transparency
            if (Random.Range(0, 4) == 0)
            {
                color.a = 0.2f;
            }
        }
        block.SetColor("_Color", color);
        renderer.SetPropertyBlock(block);
    }

    private Gradient InitGradient()
    {
        var gradient = new Gradient();
        GradientColorKey[] colorKey;
        GradientAlphaKey[] alphaKey;

        switch (preset)
        {
            case 0:
                colorKey = new GradientColorKey[2];
                colorKey[0].color = new Color(0.341f, 0.276f, 0.792f);
                colorKey[0].time = 0.0f;
                colorKey[1].color = new Color(0.651f, 0.804f, 0.164f);
                colorKey[1].time = 1.0f;
                alphaKey = new GradientAlphaKey[2];
                alphaKey[0] = new GradientAlphaKey(1.0f, 0.0f);
                alphaKey[1] = new GradientAlphaKey(1.0f, 1.0f);
                break;
            default:
                colorKey = new GradientColorKey[6];
                // #E7E6E3FF
                colorKey[0] = new GradientColorKey(new Color(0.799f, 0.792f, 0.771f), 0.383f);
                // #E8DF60FF
                colorKey[1] = new GradientColorKey(new Color(0.805f, 0.735f, 0.117f), 0.386f);
                // #7994E7FF
                colorKey[2] = new GradientColorKey(new Color(0.192f, 0.298f, 0.799f), 0.677f);
                // #E6C575FF
                colorKey[3] = new GradientColorKey(new Color(0.793f, 0.558f, 0.176f), 0.764f);
                // #636467FF
                colorKey[4] = new GradientColorKey(new Color(0.126f, 0.129f, 0.137f), 0.777f);
                // #0B0B0CFF
                colorKey[5] = new GradientColorKey(new Color(0.003f, 0.003f, 0.004f), 1.0f);
                alphaKey = new GradientAlphaKey[2];
                alphaKey[0] = new GradientAlphaKey(1.0f, 0.0f);
                alphaKey[1] = new GradientAlphaKey(1.0f, 1.0f);
                break;
        }

        gradient.SetKeys(colorKey, alphaKey);
        return gradient;
    }
}
