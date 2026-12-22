using UnityEngine;

namespace SeriaLogic;

/// <summary>The settings of one expression row, drawn next to its object.</summary>
public interface IExpressionParams
{
	public void Draw(Rect rect);
	public float MaxWidth() => 100;
	public float MinWidth() => 80;
}