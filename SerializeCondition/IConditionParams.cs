using UnityEngine;

namespace SeriaLogic
{
	/// <summary>The settings of one BoolSource row. They evaluate the object assigned to the row.</summary>
	public interface IConditionParams
	{
		public bool Evaluate(object source);
		public void Draw(Rect rect);
		public float MaxWidth() => 100;
		public float MinWidth() => 70;
	}
}