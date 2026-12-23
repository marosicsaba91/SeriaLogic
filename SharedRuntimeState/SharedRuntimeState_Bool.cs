using UnityEngine.Scripting.APIUpdating;

namespace SeriaLogic
{
	[MovedFrom(true, sourceNamespace: "SeriaLogic", sourceAssembly: "Assembly-CSharp", sourceClassName: "BoolVariableMb")]
	public class SharedRuntimeState_Bool : SharedRuntimeState<bool>
	{
		public override string ToNiceString() => Value ? "True" : "False";
	}
}    

