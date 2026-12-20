using UnityEngine;

namespace SeriaLogic
{
	public class SharedRuntimeState_Vector3 : SharedRuntimeState<Vector3>
	{
		public override string ToNiceString() => Value.ToString();
	}
}