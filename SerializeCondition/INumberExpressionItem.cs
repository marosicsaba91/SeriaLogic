namespace SeriaLogic;

/// <summary>The settings of one IntSource or FloatSource row. They evaluate the object assigned to the row to an int or a float.</summary>
public interface INumberExpressionParams : IExpressionParams
{
	public Number Evaluate(object source);
}

public interface INumberExpressionItem : IChangingObjectProvider { }

/// <summary>
/// Declares the params that evaluate the object in an IntSource or FloatSource row. An int, float or bool state needs no
/// declaration: its value is used.
/// </summary>
public interface INumberExpressionItem<TParams> : INumberExpressionItem
	where TParams : INumberExpressionParams { }