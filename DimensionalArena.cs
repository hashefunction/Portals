using System;
using UnityEngine;

namespace ULTRAKILL.Portal
{
	// Token: 0x02000714 RID: 1812
	public class DimensionalArena : MonoBehaviour
	{
		// Token: 0x06002B76 RID: 11126 RVA: 0x00141B94 File Offset: 0x0013FD94
		private void Start()
		{
			this.boundsA = this.CalculateBounds(this.volumeA);
			this.boundsB = this.CalculateBounds(this.volumeB);
		}

		// Token: 0x06002B77 RID: 11127 RVA: 0x00141BBA File Offset: 0x0013FDBA
		private Bounds CalculateBounds(Transform volume)
		{
			return new Bounds(volume.position, volume.lossyScale);
		}

		// Token: 0x06002B78 RID: 11128 RVA: 0x00141BCD File Offset: 0x0013FDCD
		public bool TryGetPortalSide(Vector3 position, out PortalSide side)
		{
			if (this.boundsA.Contains(position))
			{
				side = PortalSide.Enter;
				return true;
			}
			if (this.boundsB.Contains(position))
			{
				side = PortalSide.Exit;
				return true;
			}
			side = (PortalSide)0;
			return false;
		}

		// Token: 0x06002B79 RID: 11129 RVA: 0x00141BFC File Offset: 0x0013FDFC
		public Vector3 TransformPoint(Vector3 position, PortalSide fromSide)
		{
			return this.portal.GetTravelMatrix(fromSide).MultiplyPoint3x4(position);
		}

		// Token: 0x06002B7A RID: 11130 RVA: 0x00141C20 File Offset: 0x0013FE20
		private void OnDrawGizmos()
		{
			if (this.volumeA != null)
			{
				Gizmos.color = Color.red;
				Gizmos.matrix = this.volumeA.localToWorldMatrix;
				Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
			}
			if (this.volumeB != null)
			{
				Gizmos.color = Color.blue;
				Gizmos.matrix = this.volumeB.localToWorldMatrix;
				Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
			}
			Gizmos.matrix = Matrix4x4.identity;
		}

		// Token: 0x04003556 RID: 13654
		[Header("Enter portal side")]
		[SerializeField]
		private Transform volumeA;

		// Token: 0x04003557 RID: 13655
		[Header("Exit portal side")]
		[SerializeField]
		private Transform volumeB;

		// Token: 0x04003558 RID: 13656
		[Space]
		[SerializeField]
		private Portal portal;

		// Token: 0x04003559 RID: 13657
		private Bounds boundsA;

		// Token: 0x0400355A RID: 13658
		private Bounds boundsB;
	}
}
