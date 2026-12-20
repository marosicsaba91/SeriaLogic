using UnityEngine;

namespace SeriaLogic
{
	[CreateAssetMenu(menuName = "SeriaLogic/Shared Runtime Global State/Vector3")]
	public class SharedRuntimeGlobalState_Vector3 : SharedRuntimeGlobalState<Vector3>
	{
		public override string ToNiceString() => Value.ToString();
	}
}