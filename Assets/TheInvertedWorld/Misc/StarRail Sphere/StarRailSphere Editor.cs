// Unused. See Skybox star impl.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StarRailSphereEditor : MonoBehaviour
{
    [SerializeField] private GameObject starPrefab;
    [SerializeField] private int starCount = 100;

    [SerializeField] private float sphereRadius = 10f;
    [SerializeField] private float sphereLocalZ = 5f;
    [SerializeField] private float trailTimeMin = 0.5f;
    [SerializeField] private float trailTimeMax = 2f;

    [ContextMenu("Generate Stars")]
    private void GenerateStars()
    {
        // Validate
        if (starPrefab == null)
        {
            Debug.LogWarning("Star prefab is not assigned.");
            return;
        }

        if (sphereRadius <= 0f)
        {
            Debug.LogWarning("sphereRadius must be > 0.");
            return;
        }

        if (starCount <= 0)
        {
            Debug.LogWarning("starCount must be > 0.");
            return;
        }

        if (trailTimeMin > trailTimeMax)
        {
            // swap to keep a valid range
            float t = trailTimeMin;
            trailTimeMin = trailTimeMax;
            trailTimeMax = t;
        }

        // Remove existing children (regenerate)
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var child = transform.GetChild(i).gameObject;
            // Use immediate destroy so it works from editor context menu cleanly
            DestroyImmediate(child);
        }

        // Compute a reasonable minimum distance (poisson-disk-like)
        float area = Mathf.PI * sphereRadius * sphereRadius;
        float expectedSpacing = Mathf.Sqrt(area / Mathf.Max(1, starCount));
        // Keep min distance as a fraction of expected spacing so we can still place all points
        float minDist = Mathf.Max(0.01f, expectedSpacing * 0.5f);

        var placedPositions = new List<Vector2>(starCount);
        int placed = 0;
        int attempts = 0;
        int maxAttempts = Mathf.Max(1000, starCount * 50);

        while (placed < starCount && attempts < maxAttempts)
        {
            attempts++;

            // Uniform random point in a circle
            float angle = Random.value * Mathf.PI * 2f;
            float radius = sphereRadius * Mathf.Sqrt(Random.value);
            Vector2 candidate = new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);

            bool tooClose = false;
            for (int j = 0; j < placedPositions.Count; j++)
            {
                if (Vector2.SqrMagnitude(placedPositions[j] - candidate) < (minDist * minDist))
                {
                    tooClose = true;
                    break;
                }
            }

            if (tooClose) continue;

            // Accept candidate
            placedPositions.Add(candidate);

            // Instantiate prefab as child
            var go = Instantiate(starPrefab, transform);
            go.transform.localPosition = new Vector3(candidate.x, candidate.y, sphereLocalZ);
            go.transform.localRotation = Quaternion.identity;

            // Randomize TrailRenderer.time on any TrailRenderer(s) in children
            float ttime = Random.Range(trailTimeMin, trailTimeMax);
            var trailRenderers = go.GetComponentsInChildren<TrailRenderer>(true);
            for (int k = 0; k < trailRenderers.Length; k++)
            {
                trailRenderers[k].time = ttime;
            }

            placed++;
        }

        if (placed < starCount)
        {
            Debug.LogWarningFormat(this, "Placed {0}/{1} stars after {2} attempts. Try increasing radius or lowering min distance/ star count.", placed, starCount, attempts);
        }
        else
        {
            Debug.LogFormat(this, "Placed {0} stars after {1} attempts.", placed, attempts);
        }
    }
}
