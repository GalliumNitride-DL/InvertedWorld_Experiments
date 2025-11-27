using UnityEngine;

namespace DLFC
{
    public class EndingPyramid : MonoBehaviour
    {
        [SerializeField] private Transform left;
        [SerializeField] private Transform right;
        [SerializeField] private float time = 1f;
        [SerializeField] private float scale = 1f;

        [SerializeField] private AnimationCurve curve = new(new Keyframe(0.0f, 0.0f, 1.0f, 1.0f),
            new Keyframe(1.0f, 1.0f, 1.0f, 1.0f));
    }
}