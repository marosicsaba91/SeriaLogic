using System;
using System.Collections.Generic;
using UnityEngine;

namespace SeriaLogic
{
	[Serializable]
	public class AutoState
	{
		public string stateName = "State";
		public SerializedCondition stateCondition;
	}

	public enum StateEvaluationMode
	{
		LastBeforeFirstFalse,
		FirstTrue,
		LastTrue,
	}

	public sealed class AutoStateMachine : SharedRuntimeState<int>
	{
		public StateEvaluationMode evaluationMode = StateEvaluationMode.LastBeforeFirstFalse;
		public List<AutoState> states;

		readonly HashSet<IChanging> _changeSourcesToListen = new();

		void Awake()
		{
			if (!Application.isPlaying) return;

			_changeSourcesToListen.Clear();

			foreach (AutoState state in states)
				state?.stateCondition?.FindAllPossibleChangeSources(_changeSourcesToListen);

			foreach (IChanging source in _changeSourcesToListen)
				source.StateChanged += OnEvaluateNeeded;
		}

		void OnDestroy()
		{
			foreach (IChanging source in _changeSourcesToListen)
				source.StateChanged -= OnEvaluateNeeded;
		}

		void Start()
		{
			SetValueWithForcedInvoke(EvaluateState());
		}

		void OnEvaluateNeeded()
		{
			Value = EvaluateState();
		}

		int EvaluateState()
		{
			if (states == null || states.Count == 0)
				return -1;

			int lastTrueIndex = -1;
			for (int i = 0; i < states.Count; i++)
			{
				AutoState state = states[i];
				bool result = state?.stateCondition != null && state.stateCondition.Evaluate();

				switch (evaluationMode)
				{
					case StateEvaluationMode.FirstTrue:
						if (result)
							return i + 1;
						break;
					case StateEvaluationMode.LastBeforeFirstFalse:
						if (!result)
							return lastTrueIndex + 1;
						lastTrueIndex = i;
						break;
					case StateEvaluationMode.LastTrue:
						if (result)
							lastTrueIndex = i;
						break;
					default:
						throw new ArgumentOutOfRangeException();
				}
			}

			return evaluationMode == StateEvaluationMode.FirstTrue ? 0 : (lastTrueIndex + 1);
		}
	}

}