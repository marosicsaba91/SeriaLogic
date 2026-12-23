using System;

namespace SeriaLogic;

// Derive from one of these to use a type in the expressions. Its fields are the settings of the row, and T needs nothing else.
// One is enough for a type and result. It comes before the IValues of the type.

[Serializable]
public abstract class ExpressionItemBool<T> : IExpressionConversion where T : IChangingObjectProvider
{
	public abstract bool Evaluate(T source);
	ExpressionValue IExpressionConversion.Evaluate(object source) => Evaluate((T)source);
}

[Serializable]
public abstract class ExpressionItemInt<T> : IExpressionConversion where T : IChangingObjectProvider
{
	public abstract int Evaluate(T source);
	ExpressionValue IExpressionConversion.Evaluate(object source) => Evaluate((T)source);
}

[Serializable]
public abstract class ExpressionItemFloat<T> : IExpressionConversion where T : IChangingObjectProvider
{
	public abstract float Evaluate(T source);
	ExpressionValue IExpressionConversion.Evaluate(object source) => Evaluate((T)source);
}
