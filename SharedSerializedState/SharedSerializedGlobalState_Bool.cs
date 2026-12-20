using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace SeriaLogic
{
	[MovedFrom(true, sourceNamespace: "SeriaLogic", sourceAssembly: "Assembly-CSharp", sourceClassName: "SettingBoolSo")]
	[CreateAssetMenu(menuName = "SeriaLogic/Shared Serialized Global State/Bool")]
	public class SharedSerializedGlobalState_Bool : SharedSerializedGlobalState<bool>, IParameterizedCondition<BoolParameterCondition>
	{
		public bool EvaluateCondition(BoolParameterCondition parameters) => parameters.isNegated ? !Value : Value;
		public override string ToNiceString() => Value ? "True" : "False";
	}
}


