using UnityEngine;

namespace SeriaLogic
{
	[CreateAssetMenu(menuName = "SeriaLogic/Shared Runtime Global State/Vector2")]
	public class SharedRuntimeGlobalState_Vector2 : SharedRuntimeGlobalState<Vector2>
	{
		public override string ToNiceString() => Value.ToString();
	}
}