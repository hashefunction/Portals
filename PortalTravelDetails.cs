using System;
using UnityEngine;

namespace ULTRAKILL.Portal
{
	// Token: 0x020006D5 RID: 1749
	public struct PortalTravelDetails
	{
		// Token: 0x06002A37 RID: 10807 RVA: 0x001395A8 File Offset: 0x001377A8
		public static PortalTravelDetails WithInteresction(PortalHandleSequence portalSequence, PortalTraversalV2[] additionalTraversals, Matrix4x4 enterToExit, Vector3 intersection)
		{
			return new PortalTravelDetails
			{
				portalSequence = portalSequence,
				additionalTraversals = additionalTraversals,
				enterHandle = portalSequence[0],
				exitHandle = portalSequence[portalSequence.Count - 1].Reverse(),
				enterToExit = enterToExit,
				isIntersectTraversal = true,
				intersection = intersection
			};
		}

		// Token: 0x06002A38 RID: 10808 RVA: 0x00139614 File Offset: 0x00137814
		public static PortalTravelDetails WithNavOffset(PortalHandle portalHandle, Matrix4x4 enterToExit, float navDistance, bool calculateLinkEndPos)
		{
			return new PortalTravelDetails
			{
				portalSequence = new PortalHandleSequence(new PortalHandle[]
				{
					portalHandle
				}),
				enterHandle = portalHandle,
				exitHandle = portalHandle.Reverse(),
				enterToExit = enterToExit,
				isLinkTraversal = true,
				navDistance = navDistance,
				calculateLinkEndPos = calculateLinkEndPos
			};
		}

		// Token: 0x04003441 RID: 13377
		public PortalHandleSequence portalSequence;

		// Token: 0x04003442 RID: 13378
		public PortalTraversalV2[] additionalTraversals;

		// Token: 0x04003443 RID: 13379
		public PortalHandle enterHandle;

		// Token: 0x04003444 RID: 13380
		public PortalHandle exitHandle;

		// Token: 0x04003445 RID: 13381
		public Matrix4x4 enterToExit;

		// Token: 0x04003446 RID: 13382
		public bool isIntersectTraversal;

		// Token: 0x04003447 RID: 13383
		public Vector3 intersection;

		// Token: 0x04003448 RID: 13384
		public bool isLinkTraversal;

		// Token: 0x04003449 RID: 13385
		public float navDistance;

		// Token: 0x0400344A RID: 13386
		public bool calculateLinkEndPos;

		// Token: 0x0400344B RID: 13387
		public bool blocked;
	}
}
