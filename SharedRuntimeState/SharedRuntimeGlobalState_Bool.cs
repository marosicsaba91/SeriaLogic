using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace SeriaLogic;


[MovedFrom(true, sourceNamespace: "SeriaLogic", sourceAssembly: "Assembly-CSharp", sourceClassName: "BoolVariableSo")]
[CreateAssetMenu(menuName = "SeriaLogic/Shared Runtime Global State/Bool")]
public class SharedRuntimeGlobalState_Bool : SharedRuntimeGlobalState<bool>
{
	public override string ToNiceString() => Value ? "True" : "False";
}