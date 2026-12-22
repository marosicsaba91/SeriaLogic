namespace SeriaLogic
{
	/// <summary>The settings of one BoolSource row. They evaluate the object assigned to the row.</summary>
	public interface IConditionParams : IExpressionParams
	{
		public bool Evaluate(object source);
	}
}