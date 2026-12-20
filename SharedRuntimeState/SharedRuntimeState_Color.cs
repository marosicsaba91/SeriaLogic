using UnityEngine;

namespace SeriaLogic
{
	public class SharedRuntimeState_Color : SharedRuntimeState<Color>
	{
		public override string ToNiceString() => "#" + ColorUtility.ToHtmlStringRGBA(Value);
	}
}