using UnityEngine;

namespace SeriaLogic;

/// <summary>Draws the settings of an expression row next to its object. Without this, the public fields are drawn.</summary>
public interface IExpressionParams
{
	/// <summary>The horizontal space between the controls of a row.</summary>
	public const float Spacing = 1;

	public void Draw(Rect rect);
	public float MaxWidth() => 100;
	public float MinWidth() => 80;
}
