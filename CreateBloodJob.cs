using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace ULTRAKILL.Portal
{
	// Token: 0x020006E3 RID: 1763
	[BurstCompile]
	public struct CreateBloodJob : IJobFor
	{
		// Token: 0x06002A6E RID: 10862 RVA: 0x0013B334 File Offset: 0x00139534
		public void Execute(int index)
		{
			BloodsplatterMetadata bloodsplatterMetadata = this.shouldCreate[index];
			if (!bloodsplatterMetadata.exists)
			{
				return;
			}
			if (this.hits[index].colliderInstanceID == 0)
			{
				return;
			}
			if (this.intersections[index].intersection.distance < this.hits[index].distance)
			{
				return;
			}
			this.queue.Enqueue(new BloodstainCreateCommand
			{
				hit = this.hits[index],
				halfChance = bloodsplatterMetadata.halfChance,
				splatterId = bloodsplatterMetadata.instanceId
			});
		}

		// Token: 0x04003484 RID: 13444
		[ReadOnly]
		public NativeArray<RaycastHit> hits;

		// Token: 0x04003485 RID: 13445
		[ReadOnly]
		public NativeArray<IntersectionAndIndex> intersections;

		// Token: 0x04003486 RID: 13446
		[ReadOnly]
		public NativeArray<BloodsplatterMetadata> shouldCreate;

		// Token: 0x04003487 RID: 13447
		[WriteOnly]
		public NativeQueue<BloodstainCreateCommand>.ParallelWriter queue;
	}
}
