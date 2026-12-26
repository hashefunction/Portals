using System;
using ULTRAKILL.Portal.Native;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace ULTRAKILL.Portal
{
	// Token: 0x020006FD RID: 1789
	[BurstCompile]
	public struct PortalVisionJob : IJobFor
	{
		// Token: 0x06002AEA RID: 10986 RVA: 0x0013FB14 File Offset: 0x0013DD14
		public void Execute(int index)
		{
			int length = this.handles.Length;
			int num = index * length;
			float4x4 float4x = this.transforms[index];
			PortalVertices portalVertices = this.verts[index];
			float4 c = float4x.c2;
			float4 c2 = float4x.c3;
			for (int i = 0; i < length; i++)
			{
				float4x4 float4x2 = this.transforms[i];
				float4 c3 = float4x2.c2;
				if (math.dot(c, c3) >= 0.99f)
				{
					this.visionPossible[num + i] = false;
				}
				else
				{
					PortalVertices portalVertices2 = this.verts[i];
					float4 c4 = float4x2.c3;
					bool flag = portalVertices2.IsBehindPlane(c2.xyz, -c.xyz);
					bool flag2 = portalVertices.IsBehindPlane(c4.xyz, -c3.xyz);
					if (flag || flag2)
					{
						this.visionPossible[num + i] = false;
					}
				}
			}
		}

		// Token: 0x04003525 RID: 13605
		[ReadOnly]
		public NativeArray<PortalHandle> handles;

		// Token: 0x04003526 RID: 13606
		[ReadOnly]
		public NativeArray<float4x4> transforms;

		// Token: 0x04003527 RID: 13607
		[ReadOnly]
		public NativeArray<PortalVertices> verts;

		// Token: 0x04003528 RID: 13608
		[NativeDisableParallelForRestriction]
		[WriteOnly]
		public NativeArray<bool> visionPossible;
	}
}
