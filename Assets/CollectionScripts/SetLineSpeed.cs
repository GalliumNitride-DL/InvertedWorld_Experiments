using UnityEngine;

namespace DLFC
{
	[RequireComponent(typeof(Collider))]
	public class SetLineSpeed : MonoBehaviour
	{
		[SerializeField] private float speed = 10f;
		[SerializeField] private Line limit;
		[SerializeField] private Line targetLine;
	}
}
