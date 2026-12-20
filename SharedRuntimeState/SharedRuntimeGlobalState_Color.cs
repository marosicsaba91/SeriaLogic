using UnityEngine;

namespace SeriaLogic
{
	[CreateAssetMenu(menuName = "SeriaLogic/Shared Runtime Global State/Color")]
	public class SharedRuntimeGlobalState_Color : SharedRuntimeGlobalState<Color>
	{
		public override string ToNiceString() => "#" + ColorUtility.ToHtmlStringRGBA(Value);
	}
}