using System.Collections.Generic;

namespace SeriaLogic
{
	public class SharedSerializedState_Bool : SharedSerializedState<bool>
	{
		public override string ToNiceString() => Value ? "True" : "False";
	}
}
