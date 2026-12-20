using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace SeriaLogic
{
	[Serializable]
	public struct BoolParameterCondition : IInlineDrawable
	{
		public bool isNegated;

		public void Draw(Rect rect)
		{
#if UNITY_EDITOR
			if (GUI.Button(rect, isNegated ? "is FALSE" : "is TRUE"))
				isNegated = !isNegated;
#endif
		}

		public float MaxWidth() => 100;
		public float MinWidth() => 70;
	}

	[MovedFrom(true, sourceNamespace: "SeriaLogic", sourceAssembly: "Assembly-CSharp", sourceClassName: "BoolVariableSo")]
	[CreateAssetMenu(menuName = "SeriaLogic/Shared Runtime Global State/Bool")]
	public class SharedRuntimeGlobalState_Bool : SharedRuntimeGlobalState<bool>, IParameterizedCondition<BoolParameterCondition>, IValue<int>, IValue<float>
	{
		int _value1;
		float _value2;
		public bool EvaluateCondition(BoolParameterCondition parameters) => parameters.isNegated ? !Value : Value;

		public override string ToNiceString() => Value ? "True" : "False";

		int IValue<int>.Value
		{
			get =>  Value ? 1 : 0;
			set => Value = value != 0;
		}
		
		float IValue<float>.Value
		{
			get => Value ? 1f : 0f;
			set => Value = value != 0;
		}

	}
}
