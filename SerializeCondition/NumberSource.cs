using System;

namespace SeriaLogic;

/// <summary>An expression that ends as an int. It calculates like a <see cref="FloatSource"/>, and truncates only the result.</summary>
[Serializable]
public class IntSource : ExpressionSource<int>
{
	internal override ResultType ValueType => ResultType.Int;
	protected override int ToValue(ExpressionValue result) => result.Number.ToInt();
}

/// <summary>An expression that ends as a float.</summary>
[Serializable]
public class FloatSource : ExpressionSource<float>
{
	internal override ResultType ValueType => ResultType.Float;
	protected override float ToValue(ExpressionValue result) => result.Number.ToFloat();
}
