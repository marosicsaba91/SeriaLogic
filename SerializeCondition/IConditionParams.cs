using UnityEngine;

namespace SeriaLogic
{
	public interface IConditionParams
	{
		public void Draw(Rect rect);
		public float MaxWidth() => 100;
		public float MinWidth() => 70;
	}

	/// <summary>Params that evaluate a state themselves, so an int, float, bool or enum state needs no IParameterizedCondition.</summary>
	public interface IStateConditionParams : IConditionParams
	{
		public bool EvaluateState(object state);
	}
}