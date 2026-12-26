using System;
using ULTRAKILL.Portal.Native;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using UnityEngine;

namespace ULTRAKILL.Portal
{
	// Token: 0x020006DF RID: 1759
	[BurstCompile]
	public struct ParticleIntersectionJob : IJobFor
	{
		// Token: 0x06002A6C RID: 10860 RVA: 0x0013AFC8 File Offset: 0x001391C8
		public void Execute(int index)
		{
			RaycastCommand raycastCommand = this.rays[index];
			PortalRay portalRay = new PortalRay
			{
				start = raycastCommand.from,
				direction = raycastCommand.direction,
				distanceSq = raycastCommand.distance * raycastCommand.distance
			};
			this.intersections[index] = new IntersectionAndIndex
			{
				index = index,
				intersection = new NativePortalIntersection
				{
					handle = PortalHandle.None,
					distance = float.PositiveInfinity
				}
			};
			ReadOnlySpan<NativePortal> readOnlySpan = this.scene.portals.AsArray().AsReadOnlySpan();
			for (int i = 0; i < readOnlySpan.Length; i++)
			{
				NativePortalIntersection nativePortalIntersection;
				if (readOnlySpan[i].Raycast(portalRay, out nativePortalIntersection, false) && nativePortalIntersection.distance < this.intersections[index].intersection.distance)
				{
					this.intersections[index] = new IntersectionAndIndex
					{
						index = index,
						intersection = nativePortalIntersection
					};
				}
			}
		}

		// Token: 0x04003475 RID: 13429
		[ReadOnly]
		public NativePortalScene scene;

		// Token: 0x04003476 RID: 13430
		[NativeDisableContainerSafetyRestriction]
		[ReadOnly]
		public NativeArray<RaycastCommand> rays;

		// Token: 0x04003477 RID: 13431
		[NativeDisableContainerSafetyRestriction]
		public NativeArray<IntersectionAndIndex> intersections;
	}
}
