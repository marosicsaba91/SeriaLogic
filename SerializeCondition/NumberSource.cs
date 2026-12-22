using System;
using UnityEngine;

namespace SeriaLogic;

public enum ArithmeticOperation { Add, Subtract, Multiply, Divide, Modulo, Power }

[Serializable]
public class NumberExpressionItem : ExpressionItem
{
	[Tooltip("The value while no object is assigned. A whole number is an int, otherwise it is a float.")]
	public double constantValue; // Holds every int and float exactly

	public ArithmeticOperation operation;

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
		_ => throw new ArgumentOutOfRangeException()
	};

	protected override bool IsAppliedFirst(int leftOperatorRow, int rightOperatorRow)
	{
		int left = Precedence(items[leftOperatorRow].operation);
		int right = Precedence(items[rightOperatorRow].operation);
		return left > right || left == right && left < 2; // 2 ^ 3 ^ 2 is 2 ^ (3 ^ 2)
	}

	static int Precedence(ArithmeticOperation operation) => operation switch
	{
		ArithmeticOperation.Power => 2,
		ArithmeticOperation.Multiply or ArithmeticOperation.Divide or ArithmeticOperation.Modulo => 1,
		_ => 0
	};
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