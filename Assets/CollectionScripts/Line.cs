
using UnityEngine;
using UnityEngine.Events;

namespace DLFC
{
    public class Skin
    {
        public void EndFly() {}
    }

    [RequireComponent(typeof(BoxCollider))]
    public partial class Line : MonoBehaviour
    {
        public void GoOffset(Vector3 offset) {}

        public class _Events
        {
            public OnLineTurn OnTurn;
        }

        public _Events Events;

        public void Turn(bool turn) {}

        public Skin Skin;
    }
}
