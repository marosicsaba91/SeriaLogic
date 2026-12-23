namespace SeriaLogic;

/// <summary>The settings of one expression row that turn its object into the value of the row.</summary>
public interface IExpressionConversion
{
	ExpressionValue Evaluate(object source);
}
