using UnityEngine;

namespace SeriaLogic;

/// <summary>Draws the settings of an expression row next to its object. Without this, the public fields are drawn.</summary>
public interface IExpressionParams
{
	public void Draw(Rect rect);
	public float MaxWidth() => 100;
	public float MinWidth() => 80;
}
