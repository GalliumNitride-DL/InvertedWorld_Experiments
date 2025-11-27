using System.Collections;
using System.Collections.Generic;
using DLFC;
using TMPro;
using UnityEngine;

[ExecuteInEditMode]
public class InvWorldPercentageInterface : MonoBehaviour
{
    [SerializeField] private Material[] materialsToChange;
    [SerializeField] private TMP_Text[] fontsToChange;

    public float alpha = 0f; // alpha of color

    private float previousAlpha = 0f;

    private int previousPercentage = -1;

    private void Update()
    {
        if (!Mathf.Approximately(previousAlpha, alpha))
        {

            previousAlpha = alpha;

            foreach (var mat in materialsToChange)
            {
                var color = mat.color;
                color.a = alpha;
                mat.color = color;
            }

            foreach (var font in fontsToChange)
            {
                var color = font.color;
                color.a = alpha;
                font.color = color;
            }
        }
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            return;
        }
#endif
        var percentage = GameController.Instance.Percentage;

        if (previousPercentage != percentage)
        {
            previousPercentage = percentage;

            foreach (var font in fontsToChange)
            {
                // keep 2 integer digits
                font.text = percentage.ToString("00") + "%";
            }
        }
    }
}
