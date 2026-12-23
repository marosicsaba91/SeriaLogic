#if UNITY_EDITOR
using SeriaLogic.Editor;
#endif
using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SeriaLogic
{
	public interface IEnumCondition<TEnum> : IParameterizedCondition<EnumCondition<TEnum>> where TEnum : Enum
	{
		TEnum ParameterizedConditionState { get; }
	}
	
	[NoAutoStaticsCleanup]
	[Serializable]
	public partial class EnumCondition<TEnum> : IConditionParams where TEnum : Enum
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
			if (GUI.Button(rect.SliceOut(30, Side.Left), isNegated ? "not" : "is", GUI.skin.button))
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
		public bool Evaluate(object source) => source switch
		{
			IEnumCondition<TEnum> condition => Evaluate(condition.ParameterizedConditionState),
			IValue<TEnum> value => Evaluate(value.Value),
			_ => false
		};
		
		[System.Text.RegularExpressions.GeneratedRegex("(?<!^)([A-Z])")]
		private static partial System.Text.RegularExpressions.Regex MyRegex();
	}

}

