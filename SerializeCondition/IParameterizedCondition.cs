namespace SeriaLogic
{
	public interface IParameterizedCondition : IChangingObjectProvider { }

	/// <summary>
	/// Declares the params that evaluate the object in a BoolSource row. An int, float, bool or enum state needs no
	/// declaration: it has its built-in params.
	/// </summary>
	public interface IParameterizedCondition<TConditionParams> : IParameterizedCondition
		where TConditionParams : IConditionParams { }
}
