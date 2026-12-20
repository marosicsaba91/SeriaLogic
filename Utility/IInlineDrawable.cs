using UnityEngine;

namespace SeriaLogic
{
	public interface IInlineDrawable
	{
		public void Draw(Rect rect);

		public float MaxWidth() => float.PositiveInfinity;
		public float MinWidth() => 0;
	}
}