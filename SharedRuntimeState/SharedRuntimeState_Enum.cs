using System;
using System.Collections.Generic;
using MUtility;
using Unity.Scripting.LifecycleManagement;
using UnityEngine.Scripting.APIUpdating;

namespace SeriaLogic
{
	public interface IEnum
	{
		IReadOnlyList<string> EnumNames { get; }
		int EnumIndex { get; set; }
	}

	[NoAutoStaticsCleanup]
	[MovedFrom(true, sourceNamespace: "SeriaLogic", sourceAssembly: "Assembly-CSharp", sourceClassName: "EnumVariableMb")]
	public abstract class SharedRuntimeState_Enum<TEnum> : SharedRuntimeState<TEnum>, IValue<int>, IValue<float>, IEnumCondition<TEnum>, IEnum
		where TEnum : unmanaged, Enum
	{
		public TEnum ParameterizedConditionState => Value;

		public int IntValue
		{
			get => Convert.ToInt32(Value);
			set => Value = (TEnum)Enum.ToObject(typeof(TEnum), value);
		}

		int IValue<int>.Value
		{
			get => IntValue;
			set => IntValue = value;
		}

		float IValue<float>.Value
		{
			get => IntValue;
			set => IntValue = UnityEngine.Mathf.RoundToInt(value);
		}

		public IReadOnlyList<string> EnumNames => EnumMetadata<TEnum>.names;

		public int EnumIndex
		{
			get => EnumMetadata<TEnum>.values.IndexOf(Value);

			set
			{
				if ((uint)value >= (uint)EnumMetadata<TEnum>.values.Length) return;
				Value = EnumMetadata<TEnum>.values[value];
			}
		}

		public override string ToNiceString()
		{
			int index = EnumIndex;
			return index >= 0 && index < EnumNames.Count ? EnumNames[index] : Value.ToString();
		}
	}

	[NoAutoStaticsCleanup]
	[MovedFrom(true, sourceNamespace: "SeriaLogic", sourceAssembly: "Assembly-CSharp", sourceClassName: "EnumVariableSo")]
	public abstract class SharedRuntimeGlobalState_Enum<TEnum> : SharedRuntimeGlobalState<TEnum>, IValue<int>, IValue<float>, IEnumCondition<TEnum>, IEnum
		where TEnum : unmanaged, Enum
	{
		public TEnum ParameterizedConditionState => Value;

		public int IntValue
		{
			get => Convert.ToInt32(Value);
			set => Value = (TEnum)Enum.ToObject(typeof(TEnum), value);
		}

		int IValue<int>.Value
		{
			get => IntValue;
			set => IntValue = value;
		}

		float IValue<float>.Value
		{
			get => IntValue;
			set => IntValue = UnityEngine.Mathf.RoundToInt(value);
		}

		public virtual IReadOnlyList<string> EnumNames => EnumMetadata<TEnum>.names;

		public int EnumIndex
		{
			get => EnumMetadata<TEnum>.values.IndexOf(Value);

			set
			{
				if ((uint)value >= (uint)EnumMetadata<TEnum>.values.Length) return;
				Value = EnumMetadata<TEnum>.values[value];
			}
		}

		public override string ToNiceString()
		{
			int index = EnumIndex;
			return index >= 0 && index < EnumNames.Count ? EnumNames[index] : Value.ToString();
		}
	}
}