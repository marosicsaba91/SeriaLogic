using System;
using UnityEngine;

namespace SeriaLogic;

/// <summary>And and Or take every number but 0 as true, and give 1 or 0. Comma separates the values of a function.</summary>
public enum ArithmeticOperation { Add, Subtract, Multiply, Divide, Modulo, Power, And, Or, Comma }

/// <summary>
/// What an opening bracket does with its value, or with its values separated by commas. Sin and Cos take degrees.
/// The first value of Select is the index of the one it gives from the rest: the nearest one if it is out of range.
/// </summary>
public enum NumberFunction { None, Abs, Sin, Cos, Sign, Round, Min, Max, Select }

[Serializable]
public class NumberExpressionItem : ExpressionItem
{
	[Tooltip("The value while no object is assigned. A whole number is an int, otherwise it is a float.")]
	public double constantValue; // Holds every int and float exactly

	public ArithmeticOperation operation;

	/// <summary>The functions of the start brackets, from the outermost. Those over its length have none.</summary>
	public NumberFunction[] startFunctions = [];

	public NumberFunction GetStartFunction(int bracket) => bracket < startFunctions.Length ? startFunctions[bracket] : NumberFunction.None;

	public Number? LastEvaluationResult { get; private set; }

	public override void ClearEvaluationData() => LastEvaluationResult = null;

	public Number Evaluate()
	{
		Number result = conditionProvider == null ? Constant : EvaluateProvider();
		LastEvaluationResult = result;
		return result;
	}

	Number Constant => constantValue % 1 == 0 && constantValue is >= int.MinValue and <= int.MaxValue
		? (Number)(int)constantValue
		: (Number)(float)constantValue;

	Number EvaluateProvider()
	{
		if (parameterizedData is INumberExpressionParams numberParams) return numberParams.Evaluate(conditionProvider);

		switch (conditionProvider)
		{
			case IValue<float> f: return f.Value;
			case IValue<int> i: return i.Value;
			case IValue<bool> b: return b.Value ? 1 : 0;
			default:
				Debug.LogError($"{conditionProvider.name} is not a number, and has no params to evaluate it.", conditionProvider);
				return 0;
		}
	}
}

[Serializable]
public abstract class NumberSource<TValue> : ExpressionSource<TValue, Number>
{
	public NumberExpressionItem[] items = [];

	protected override ExpressionItem[] Items => items;
	protected override Number EvaluateItem(int index) => items[index].Evaluate();

	protected override Number Apply(int operatorRow, Number a, Number b) => items[operatorRow].operation switch
	{
		ArithmeticOperation.Add => a + b,
		ArithmeticOperation.Subtract => a - b,
		ArithmeticOperation.Multiply => a * b,
		ArithmeticOperation.Divide => a / b,
		ArithmeticOperation.Modulo => a % b,
		ArithmeticOperation.Power => Number.Power(a, b),
		ArithmeticOperation.And => Number.And(a, b),
		ArithmeticOperation.Or => Number.Or(a, b),
		_ => throw new ArgumentOutOfRangeException()
	};

	protected override bool IsAppliedFirst(int leftOperatorRow, int rightOperatorRow)
	{
		int left = Precedence(items[leftOperatorRow].operation);
		int right = Precedence(items[rightOperatorRow].operation);
		return left > right || left == right && left < 4; // 2 ^ 3 ^ 2 is 2 ^ (3 ^ 2)
	}

	static int Precedence(ArithmeticOperation operation) => operation switch
	{
		ArithmeticOperation.Power => 4,
		ArithmeticOperation.Multiply or ArithmeticOperation.Divide or ArithmeticOperation.Modulo => 3,
		ArithmeticOperation.Add or ArithmeticOperation.Subtract => 2,
		ArithmeticOperation.And or ArithmeticOperation.Or => 1,
		_ => 0
	};

	protected override bool IsSeparator(int operatorRow) => items[operatorRow].operation == ArithmeticOperation.Comma;

	protected override Number EvaluateBracket(int startBracketIndex, ReadOnlySpan<Number> values)
	{
		switch (GetFunction(startBracketIndex))
		{
			case NumberFunction.Abs: return Number.Abs(values[0]);
			case NumberFunction.Sin: return Number.SinOfDegrees(values[0]);
			case NumberFunction.Cos: return Number.CosOfDegrees(values[0]);
			case NumberFunction.Sign: return Number.Sign(values[0]);
			case NumberFunction.Round: return Number.Round(values[0]);
			case NumberFunction.Min:
				Number min = values[0];
				foreach (Number value in values) min = Number.Min(min, value);
				return min;
			case NumberFunction.Max:
				Number max = values[0];
				foreach (Number value in values) max = Number.Max(max, value);
				return max;
			case NumberFunction.Select:
				return values.Length == 1 ? 0 : values[1 + Mathf.Clamp(values[0].ToInt(), 0, values.Length - 2)];
			default: return values[0];
		}
	}

	NumberFunction GetFunction(int startBracketIndex)
	{
		foreach (NumberExpressionItem item in items)
		{
			if (startBracketIndex < item.startBrackets) return item.GetStartFunction(startBracketIndex);
			startBracketIndex -= item.startBrackets;
		}
		return NumberFunction.None;
	}
}

/// <summary>An arithmetic expression that ends as an int. It calculates like a <see cref="FloatSource"/>, and truncates only the result.</summary>
[Serializable]
public class IntSource : NumberSource<int>
{
	protected override int ToValue(Number result) => result.ToInt();
}

/// <summary>An arithmetic expression that ends as a float.</summary>
[Serializable]
public class FloatSource : NumberSource<float>
{
	protected override float ToValue(Number result) => result.ToFloat();
}