using System;
using UnityEngine;
using UnityEngine.Serialization;
using Object = UnityEngine.Object;

namespace SeriaLogic;

/// <summary>One row of an <see cref="ExpressionSource"/>. The constant and the operator are up to the concrete rows.</summary>
[Serializable]
public abstract class ExpressionItem
{
	public Object conditionProvider;
	[FormerlySerializedAs("parameteredData")]
	[SerializeReference] public object parameterizedData;

	public int startBrackets;
	public int endBrackets;

	public abstract void ClearEvaluationData();
}