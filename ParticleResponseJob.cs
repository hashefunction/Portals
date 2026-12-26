using System;
using Interop;
using Interop.core;
using ULTRAKILL.Portal.Native;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.ParticleSystemJobs;

namespace ULTRAKILL.Portal
{
	// Token: 0x020006E2 RID: 1762
	[BurstCompile]
	public struct ParticleResponseJob : IJobParticleSystem
	{
		// Token: 0x06002A6D RID: 10861 RVA: 0x0013B0FC File Offset: 0x001392FC
		public unsafe void Execute(ParticleSystemJobData jobData)
		{
			ParticleSystemNativeArray4 customData = jobData.customData1;
			int count = jobData.count;
			for (int i = 0; i < count; i++)
			{
				NativePortalIntersection intersection = this.intersections[i].intersection;
				RaycastHit raycastHit = this.hits[i];
				bool flag = intersection.handle.IsValid();
				bool flag2 = raycastHit.colliderInstanceID != 0;
				if (flag || flag2)
				{
					if (flag && (!flag2 || intersection.distance < raycastHit.distance))
					{
						PortalHandle handle = intersection.handle;
						NativePortal nativePortal = *this.scene.LookupPortal(handle);
						if (nativePortal.valid)
						{
							float4x4 travelMatrix = nativePortal.travelMatrix;
							customData[i] = math.float4(math.transform(travelMatrix, intersection.point), 1f);
							ParticleSystemNativeArray3 positions = jobData.positions;
							ParticleSystemNativeArray3 velocities = jobData.velocities;
							Vector3 v = positions[i];
							Vector3 v2 = velocities[i];
							float3 b = math.transform(this.toWorld, v);
							b = math.transform(travelMatrix, b);
							float3 b2 = math.rotate(this.toWorld, v2);
							b2 = math.rotate(travelMatrix, b2);
							positions[i] = math.transform(this.toLocal, b);
							velocities[i] = math.rotate(this.toLocal, b2);
							vector<Vector4> positions2 = this.trails->m_Positions;
							int num = (int)this.trails->m_MaxPositionsPerTrail;
							Span<float4> span = new Span<float4>((void*)positions2.data(), (int)positions2.size());
							Span<float4> span2 = span.Slice(num * i, num);
							for (int j = 0; j < span2.Length; j++)
							{
								ref float4 ptr = ref span2[j];
								float3 b3 = math.transform(this.toWorld, ptr.xyz);
								b3 = math.transform(travelMatrix, b3);
								ptr = new float4(math.transform(this.toLocal, b3), ptr.w);
							}
						}
					}
					else
					{
						jobData.aliveTimePercent[i] = 100f;
					}
				}
			}
		}

		// Token: 0x0400347E RID: 13438
		public float4x4 toLocal;

		// Token: 0x0400347F RID: 13439
		public float4x4 toWorld;

		// Token: 0x04003480 RID: 13440
		[ReadOnly]
		public NativePortalScene scene;

		// Token: 0x04003481 RID: 13441
		[NativeDisableContainerSafetyRestriction]
		[ReadOnly]
		public NativeSlice<IntersectionAndIndex> intersections;

		// Token: 0x04003482 RID: 13442
		[NativeDisableContainerSafetyRestriction]
		[ReadOnly]
		public NativeSlice<RaycastHit> hits;

		// Token: 0x04003483 RID: 13443
		[NativeDisableUnsafePtrRestriction]
		public unsafe ParticleTrails* trails;
	}
}
