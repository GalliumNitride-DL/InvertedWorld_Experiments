using UnityEngine;

namespace DLFC
{
	public class TriggerObstacle : MonoBehaviour
	{
		[SerializeField] private bool useTriggerExit;
		[SerializeField] private DeathCause deathCause = DeathCause.Air;
	}
}
