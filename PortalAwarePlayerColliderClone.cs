using System;
using UnityEngine;

namespace ULTRAKILL.Portal
{
	// Token: 0x02000718 RID: 1816
	[DefaultExecutionOrder(1001)]
	public class PortalAwarePlayerColliderClone : MonoBehaviour
	{
		// Token: 0x06002B95 RID: 11157 RVA: 0x00142F38 File Offset: 0x00141138
		private void OnCollisionStay(Collision collision)
		{
			if (MonoSingleton<NewMovement>.Instance.rb.isKinematic)
			{
				return;
			}
			int num = Mathf.RoundToInt(Time.fixedTime / Time.fixedDeltaTime);
			if (num != this.lastFixedFrame)
			{
				this.accumulatedVelocityChange = Vector3.zero;
				this.lastFixedFrame = num;
			}
			int contactCount = collision.contactCount;
			int i = 0;
			while (i < contactCount)
			{
				ContactPoint contact = collision.GetContact(i);
				Vector3 impulse = contact.impulse;
				Component thisCollider = contact.thisCollider;
				Collider otherCollider = contact.otherCollider;
				Vector3 positionA;
				Quaternion rotationA;
				thisCollider.transform.GetPositionAndRotation(out positionA, out rotationA);
				Vector3 positionB;
				Quaternion rotationB;
				otherCollider.transform.GetPositionAndRotation(out positionB, out rotationB);
				Vector3 b;
				if (impulse.sqrMagnitude > 0.001f)
				{
					b = this.TravelMatrix.MultiplyVector(impulse).normalized * impulse.magnitude * (1f / Time.fixedDeltaTime);
					goto IL_11C;
				}
				Vector3 vector;
				float d;
				if (!collision.rigidbody && Physics.ComputePenetration(contact.thisCollider, positionA, rotationA, contact.otherCollider, positionB, rotationB, out vector, out d))
				{
					b = this.TravelMatrix.MultiplyVector(vector).normalized * d;
					goto IL_11C;
				}
				IL_12A:
				i++;
				continue;
				IL_11C:
				this.accumulatedVelocityChange + b;
				goto IL_12A;
			}
		}

		// Token: 0x04003584 RID: 13700
		public Rigidbody TargetRigidbody;

		// Token: 0x04003585 RID: 13701
		public Matrix4x4 TravelMatrix;

		// Token: 0x04003586 RID: 13702
		public Plane PortalPlane;

		// Token: 0x04003587 RID: 13703
		private Vector3 accumulatedVelocityChange;

		// Token: 0x04003588 RID: 13704
		private int lastFixedFrame;

		// Token: 0x04003589 RID: 13705
		private const float MaxVelocityChangePerFrame = 30f;
	}
}
