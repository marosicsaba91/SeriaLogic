using UnityEngine;

namespace SeriaLogic
{
	[CreateAssetMenu(menuName = "SeriaLogic/Shared Runtime Global State/String")]
	public class SharedRuntimeGlobalState_String : SharedRuntimeGlobalState<string>
	{
		public override string ToNiceString() => Value ?? "";
	}
}