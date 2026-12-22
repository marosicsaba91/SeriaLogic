using UnityEngine;

namespace SeriaLogic
{
	public interface IConditionParams
	{
		public void Draw(Rect rect);
		public float MaxWidth() => 100;
		public float MinWidth() => 70;
	}
}