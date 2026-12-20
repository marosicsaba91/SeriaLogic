using UnityEngine;

namespace SeriaLogic
{
	public class SharedRuntimeState_Vector2 : SharedRuntimeState<Vector2>
	{
		public override string ToNiceString() => Value.ToString();
	}
}