using UnityEngine;

namespace SeriaLogic
{
	[UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "SeriaLogic", sourceAssembly: "Assembly-CSharp", sourceClassName: "Trigger2DEventTransmitter")]
	public class Trigger2DEventBroadcaster : MonoBehaviour
	{
		public delegate void Trigger2DEvent(Trigger2DEventBroadcaster broadcaster, Collider2D collider);

		public event Trigger2DEvent TriggerEnter2D = null;
		public event Trigger2DEvent TriggerExit2D = null;
		public event Trigger2DEvent TriggerStay2D = null;

		void OnTriggerEnter2D(Collider2D other) =>
			TriggerEnter2D?.Invoke(this, other);
		void OnTriggerExit2D(Collider2D other) =>
			TriggerExit2D?.Invoke(this, other);
		void OnTriggerStay2D(Collider2D other) =>
			TriggerStay2D?.Invoke(this, other);
	}
}
