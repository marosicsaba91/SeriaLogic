#if UNITY_EDITOR
using SeriaLogic.Editor;
#endif
using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SeriaLogic
{
	/// <summary>Whether an enum state is, or is not, one of its values.</summary>
	[NoAutoStaticsCleanup]
	[Serializable]
	public partial class EnumCondition<TEnum> : IExpressionConversion, IExpressionParams where TEnum : Enum
	{
		public TEnum state;
		public bool isNegated;
 
		static readonly string[] _shortStateNames;

		static EnumCondition()
		{
			TEnum[] enumValues = EnumMetadata<TEnum>.values;
			_shortStateNames = new string[enumValues.Length];
			for (int i = 0; i < enumValues.Length; i++)
			{
				string st = enumValues[i].ToString();
				// Space before capital letters
				st = MyRegex().Replace(st, " $1");
				if (st.Length > 10)
					st = st[..9] + '.';
				st = st.Trim();
				// st = st.ToUpper();
				_shortStateNames[i] = st;
			}
		}

		public void Draw(Rect rect)
		{
#if UNITY_EDITOR
			if (GUI.Button(rect.SliceOut(30, IExpressionParams.Spacing, Side.Left), isNegated ? "not" : "is", GUI.skin.button))
				isNegated = !isNegated;

			if (_shortStateNames.Length == 0)
			{
				GUI.Label(rect, "No Values", GUI.skin.button);
				return;
			}

			int stateIndex = Array.IndexOf(EnumMetadata<TEnum>.values, state);
			if (stateIndex < 0) stateIndex = 0;
			if (_shortStateNames.Length > 2)
			{
				stateIndex = UnityEditor.EditorGUI.Popup(
					rect,
					stateIndex,
					_shortStateNames,
					GUI.skin.button);
			}
			else if (_shortStateNames.Length == 2)
			{
				if (GUI.Button(rect, _shortStateNames[stateIndex]))
					stateIndex = 1 - stateIndex;
			}
			else
			{
				stateIndex = 0;
				GUI.Label(rect, _shortStateNames[0], GUI.skin.button);
			}

			state = EnumMetadata<TEnum>.values[stateIndex];
#endif
		}

		public float MaxWidth() => 100;
		public float MinWidth() => 70;

		public bool Evaluate(TEnum stateEnum) => EqualityComparer<TEnum>.Default.Equals(stateEnum, state) != isNegated;
		public ExpressionValue Evaluate(object source) => source is IValue<TEnum> value && Evaluate(value.Value);

		[System.Text.RegularExpressions.GeneratedRegex("(?<!^)([A-Z])")]
		private static partial System.Text.RegularExpressions.Regex MyRegex();
	}

	/// <summary>The value of an enum state, for the rows that use it as an enum or an int.</summary>
	[Serializable]
	public class EnumValue<TEnum> : IExpressionConversion where TEnum : Enum
	{
		public ExpressionValue Evaluate(object source) =>
			ExpressionValue.FromEnum(typeof(TEnum), Convert.ToInt32(((IValue<TEnum>)source).Value));
	}
}
