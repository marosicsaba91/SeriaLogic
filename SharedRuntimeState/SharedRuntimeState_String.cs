using UnityEngine;

namespace SeriaLogic
{
	public class SharedRuntimeState_String : SharedRuntimeState<string>
	{
		public override string ToNiceString() => Value ?? "";
	}
}