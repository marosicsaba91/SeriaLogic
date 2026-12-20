using System;
using UnityEngine;

namespace SeriaLogic
{
	public interface IParameterizedCondition
	{
		public Type ParameterType { get; }
		public bool Evaluate(object parameters);
	}

	public interface IParameterizedCondition<in T> : IParameterizedCondition
	{
		Type IParameterizedCondition.ParameterType => typeof(T);

		bool IParameterizedCondition.Evaluate(object o)
		{
			if (o == null || o.GetType() != typeof(T))
			{
				Debug.LogError($"Invalid parameter type: expected {typeof(T).FullName}, got {o?.GetType().Name ?? "null"}");
				return false;
			}
			return EvaluateCondition((T)o);
		}

		public bool EvaluateCondition(T parameters);
	}
}