using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace SeriaLogic
{
	[MovedFrom(true, sourceNamespace: "SeriaLogic", sourceAssembly: "Assembly-CSharp", sourceClassName: "SettingBoolSo")]
	[CreateAssetMenu(menuName = "SeriaLogic/Shared Serialized Global State/Bool")]
	public class SharedSerializedGlobalState_Bool : SharedSerializedGlobalState<bool>, IParameterizedCondition<ConditionParams_Bool>
	{
		public bool EvaluateCondition(ConditionParams_Bool parameters) => parameters.isNegated ? !Value : Value;
		public override string ToNiceString() => Value ? "True" : "False";
	}
}


