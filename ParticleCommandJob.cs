using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.ParticleSystemJobs;

namespace ULTRAKILL.Portal
{
	// Token: 0x020006DE RID: 1758
	[BurstCompile]
	public struct ParticleCommandJob : IJobParticleSystem
	{
		// Token: 0x06002A6B RID: 10859 RVA: 0x0013AEBC File Offset: 0x001390BC
		public void Execute(ParticleSystemJobData jobData)
		{
			ParticleSystemNativeArray4 customData = jobData.customData1;
			int count = jobData.count;
			for (int i = 0; i < count; i++)
			{
				float3 xyz = math.float4(jobData.customData1[i]).xyz;
				float3 @float = math.transform(this.toWorld, jobData.positions[i]);
				if (math.all(xyz == new float3(0f, 0f, 0f)))
				{
					xyz = this.toWorld.c3.xyz;
				}
				customData[i] = @float;
				float3 x = @float - xyz;
				this.raycasts[i] = new RaycastCommand(xyz, math.normalizesafe(x, new float3(0f, 1f, 0f)), this.parameters, math.length(x));
			}
		}

		// Token: 0x04003471 RID: 13425
		private PhysicsScene scene;

		// Token: 0x04003472 RID: 13426
		public float4x4 toWorld;

		// Token: 0x04003473 RID: 13427
		public QueryParameters parameters;

		// Token: 0x04003474 RID: 13428
		[NativeDisableContainerSafetyRestriction]
		[WriteOnly]
		public NativeSlice<RaycastCommand> raycasts;
	}
}
