using System;
using UnityEngine.Scripting.APIUpdating;

namespace SeriaLogic
{
	/// <summary>An expression that ends as a bool.</summary>
	[Serializable]
	[MovedFrom(true, sourceNamespace: "SeriaLogic", sourceAssembly: "SeriaLogic", sourceClassName: "SerializedCondition")]
	public partial class BoolSource : ExpressionSource<bool>
	{
		Action _switchedOn;
		Action _switchedOff;

		public event Action SwitchedOn
		{
			add
			{
				StartFollowingChanges();
				_switchedOn += value;
			}
			remove
			{
				_switchedOn -= value;
				StopFollowingChangesIfUnused();
			}
		}

		public event Action SwitchedOff
		{
			add
			{
				StartFollowingChanges();
				_switchedOff += value;
			}
			remove
			{
				_switchedOff -= value;
				StopFollowingChangesIfUnused();
			}
		}

		protected override bool HasSubscribers => base.HasSubscribers || _switchedOn != null || _switchedOff != null;

		protected override void RaiseValueChanged(bool result)
		{
			base.RaiseValueChanged(result);
			if (result)
				_switchedOn?.Invoke();
			else
				_switchedOff?.Invoke();
		}

		// -------------

		internal override ResultType ValueType => ResultType.Bool;
		protected override bool ToValue(ExpressionValue result) => result.IsTrue;
	}
}
