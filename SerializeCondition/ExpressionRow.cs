using System;
using UnityEngine;
using UnityEngine.Serialization;
using Object = UnityEngine.Object;

namespace SeriaLogic;

// The saved rows need Or and And to stay 0 and 1.
public enum Operator
{
	Or, And,
	Add, Subtract, Multiply, Divide, Modulo, Power,
	Equal, NotEqual, Greater, Less, GreaterOrEqual, LessOrEqual,
	/// <summary>Separates the values of Min and Max.</summary>
	Comma,
	/// <summary>Follows the condition of a Ternary.</summary>
	Then,
	/// <summary>Separates the two values of a Ternary.</summary>
	Else
}

/// <summary>What an opening bracket does with the values inside. Sin and Cos take degrees. 8 was Select.</summary>
public enum ExpressionFunction { None, Abs, Sin, Cos, Sign, Round, Min, Max, Ternary = 9 }

/// <summary>One row of an <see cref="ExpressionSource"/>: an object or a constant, and the operator after it.</summary>
[Serializable]
public class ExpressionRow
{
	public Object conditionProvider;

	/// <summary>An <see cref="IExpressionConversion"/>, or null if the value of the object is used, cast at most.</summary>
	[FormerlySerializedAs("parameteredData")]
	[SerializeReference] public object parameterizedData;

	/// <summary>The type of the row in the expression.</summary>
	public ResultType type;

	[Tooltip("The value while no object is assigned.")]
	public double constantValue; // Holds every bool, int, float and enum exactly
	/// <summary>The type of an enum constant, as "Full.Name, Assembly".</summary>
	public string enumType;

	public Operator operation;
	public int startBrackets;
	public int endBrackets;

	/// <summary>The functions of the start brackets, from the outermost. Those over its length have none.</summary>
	public ExpressionFunction[] startFunctions = [];

	[NonSerialized] string _resolvedEnumName;
	[NonSerialized] Type _resolvedEnumType;

	public ExpressionValue LastResult { get; internal set; }

	public ExpressionFunction GetStartFunction(int bracket) => bracket < startFunctions.Length ? startFunctions[bracket] : ExpressionFunction.None;

	public Type EnumType
	{
		get
		{
			if (_resolvedEnumName == enumType) return _resolvedEnumType;
			_resolvedEnumName = enumType;
			return _resolvedEnumType = string.IsNullOrEmpty(enumType) ? null : Type.GetType(enumType);
		}
	}

	public ExpressionValue Evaluate()
	{
		if (conditionProvider == null) return Constant(constantValue);
		if (parameterizedData is IExpressionConversion conversion) return conversion.Evaluate(conditionProvider).As(type);
		return ReadState(conditionProvider).As(type);
	}

	/// <summary>A value of the same type as the row has, without reading the object.</summary>
	internal ExpressionValue Sample() => Constant(0);

	ExpressionValue Constant(double value) => type switch
	{
		ResultType.Bool => value != 0,
		ResultType.Int => (int)value,
		ResultType.Float => (float)value,
		_ => ExpressionValue.FromEnum(EnumType, (int)value)
	};

	// The rows of bools and enums have conversions
	ExpressionValue ReadState(object source)
	{
		IValue<int> i = source is ISecondaryValue<int> ? null : source as IValue<int>;
		IValue<float> f = source is ISecondaryValue<float> ? null : source as IValue<float>;
		if (i != null && (type == ResultType.Int || f == null)) return i.Value;
		return f != null ? f.Value : default(ExpressionValue);
	}
}
