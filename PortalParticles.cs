using System;
using System.Collections.Generic;
using Interop;
using PrivateAPIBridge;
using ULTRAKILL.Portal.Native;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.ParticleSystemJobs;

namespace ULTRAKILL.Portal
{
	// Token: 0x020006E5 RID: 1765
	public class PortalParticles : IDisposable
	{
		// Token: 0x06002A6F RID: 10863 RVA: 0x0013B3DC File Offset: 0x001395DC
		public void Initialize(PortalScene scene)
		{
			this.scene = scene;
			this.systems.Clear();
			this.commands = new NativeList<RaycastCommand>(Allocator.Persistent);
			this.intersections = new NativeList<IntersectionAndIndex>(Allocator.Persistent);
			this.hits = new NativeList<RaycastHit>(Allocator.Persistent);
			this.commandJobs = new NativeList<JobHandle>(Allocator.Persistent);
			this.bloodMeta = new NativeList<BloodsplatterMetadata>(Allocator.Persistent);
		}

		// Token: 0x06002A70 RID: 10864 RVA: 0x0013B450 File Offset: 0x00139650
		public unsafe void ScheduleJobs(ref NativeList<JobHandle> portalDependent)
		{
			this.CompleteJobs();
			BloodsplatterManager bloodsplatterManager;
			if (!MonoSingleton<BloodsplatterManager>.TryGetInstance(out bloodsplatterManager) || !bloodsplatterManager.stainCreateQueue.IsCreated || StockMapInfo.Instance == null || this.scene == null || this.disposed)
			{
				return;
			}
			ref NativePortalScene ptr = ref this.scene.nativeScene;
			int count = this.systems.Count;
			int num = 0;
			for (int i = 0; i < count; i++)
			{
				PortalAwareParticleSystem portalAwareParticleSystem = this.systems[i];
				portalAwareParticleSystem.responseHandle.Complete();
				int particleCount = portalAwareParticleSystem._system.particleCount;
				((Interop.ParticleSystem*)((void*)portalAwareParticleSystem._system.GetCachedPtr()))->m_UpdateFence.Complete();
				particleCount = portalAwareParticleSystem._system.particleCount;
				num += particleCount;
			}
			this.commands.Resize(num, NativeArrayOptions.ClearMemory);
			this.intersections.Resize(num, NativeArrayOptions.ClearMemory);
			this.hits.Resize(num, NativeArrayOptions.ClearMemory);
			this.bloodMeta.Resize(num, NativeArrayOptions.ClearMemory);
			NativeArray<RaycastCommand> nativeArray = this.commands.AsArray();
			NativeArray<IntersectionAndIndex> nativeArray2 = this.intersections.AsArray();
			NativeArray<RaycastHit> nativeArray3 = this.hits.AsArray();
			LayerMask mask = LayerMaskDefaults.Get(LMD.Environment);
			bool continuousGibCollisions = StockMapInfo.Instance.continuousGibCollisions;
			if (continuousGibCollisions)
			{
				mask |= 16;
			}
			QueryParameters parameters = new QueryParameters(mask, false, continuousGibCollisions ? QueryTriggerInteraction.Collide : QueryTriggerInteraction.Ignore, true);
			int num2 = 0;
			ParticleCommandJob jobData = new ParticleCommandJob
			{
				parameters = parameters
			};
			ParticleResponseJob jobData2 = new ParticleResponseJob
			{
				scene = ptr,
				intersections = nativeArray2,
				hits = nativeArray3
			};
			Span<BloodsplatterMetadata> span = this.bloodMeta.AsArray().AsSpan();
			for (int j = 0; j < count; j++)
			{
				PortalAwareParticleSystem portalAwareParticleSystem2 = this.systems[j];
				portalAwareParticleSystem2._system.AllocateCustomDataAttribute(ParticleSystemCustomData.Custom1);
				int particleCount2 = portalAwareParticleSystem2._system.particleCount;
				NativeSlice<RaycastCommand> raycasts = nativeArray.Slice(num2, particleCount2);
				bool flag = portalAwareParticleSystem2.blood;
				span.Slice(num2, particleCount2).Fill(new BloodsplatterMetadata
				{
					exists = flag,
					halfChance = (flag && portalAwareParticleSystem2.blood.halfChance),
					instanceId = (flag ? portalAwareParticleSystem2.blood.GetInstanceID() : -1)
				});
				jobData.toWorld = ((portalAwareParticleSystem2._system.main.simulationSpace == ParticleSystemSimulationSpace.World) ? Matrix4x4.identity : portalAwareParticleSystem2.toWorld);
				jobData.raycasts = raycasts;
				JobHandle jobHandle = jobData.Schedule(portalAwareParticleSystem2._system, default(JobHandle));
				this.commandJobs.Add(jobHandle);
				num2 += particleCount2;
			}
			JobHandle.ScheduleBatchedJobs();
			JobHandle jobHandle2 = JobHandle.CombineDependencies(this.commandJobs.AsArray());
			portalDependent.Add(jobHandle2);
			JobHandle jobHandle3 = RaycastCommand.ScheduleBatch(this.commands.AsArray(), this.hits.AsArray(), 64, 1, jobHandle2);
			ParticleIntersectionJob particleIntersectionJob = new ParticleIntersectionJob
			{
				scene = ptr,
				intersections = nativeArray2,
				rays = nativeArray
			};
			JobHandle job = ref particleIntersectionJob.ScheduleParallelByRef(this.commands.Length, 64, jobHandle2);
			portalDependent.Add(job);
			CreateBloodJob createBloodJob = new CreateBloodJob
			{
				queue = bloodsplatterManager.stainCreateQueue.AsParallelWriter(),
				hits = nativeArray3,
				intersections = nativeArray2,
				shouldCreate = this.bloodMeta.AsArray()
			};
			this.createBloodHandle = ref createBloodJob.ScheduleParallelByRef(this.commands.Length, 128, jobHandle3);
			JobHandle dependsOn = JobHandle.CombineDependencies(job, jobHandle3);
			JobHandle.ScheduleBatchedJobs();
			num2 = 0;
			for (int k = 0; k < count; k++)
			{
				PortalAwareParticleSystem portalAwareParticleSystem3 = this.systems[k];
				int particleCount3 = portalAwareParticleSystem3._system.particleCount;
				NativeSlice<IntersectionAndIndex> nativeSlice = nativeArray2.Slice(num2, particleCount3);
				NativeSlice<RaycastHit> nativeSlice2 = nativeArray3.Slice(num2, particleCount3);
				bool flag2 = portalAwareParticleSystem3._system.main.simulationSpace == ParticleSystemSimulationSpace.World;
				jobData2.toWorld = (flag2 ? Matrix4x4.identity : portalAwareParticleSystem3.toWorld);
				jobData2.toLocal = (flag2 ? Matrix4x4.identity : portalAwareParticleSystem3.toLocal);
				jobData2.intersections = nativeSlice;
				jobData2.hits = nativeSlice2;
				jobData2.trails = &((Interop.ParticleSystem*)((void*)portalAwareParticleSystem3._system.GetCachedPtr()))->m_Particles[0].Value->trails;
				portalAwareParticleSystem3.responseHandle = jobData2.Schedule(portalAwareParticleSystem3._system, dependsOn);
				portalDependent.Add(portalAwareParticleSystem3.responseHandle);
				num2 += particleCount3;
			}
			JobHandle.ScheduleBatchedJobs();
		}

		// Token: 0x06002A71 RID: 10865 RVA: 0x0013B948 File Offset: 0x00139B48
		public void CompleteJobs()
		{
			this.createBloodHandle.Complete();
			if (this.commandJobs.IsCreated)
			{
				JobHandle.CompleteAll(this.commandJobs.AsArray());
				this.commandJobs.Clear();
			}
		}

		// Token: 0x06002A72 RID: 10866 RVA: 0x0013B97D File Offset: 0x00139B7D
		public void Register(PortalAwareParticleSystem system)
		{
			this.systems.Add(system);
		}

		// Token: 0x06002A73 RID: 10867 RVA: 0x0013B98B File Offset: 0x00139B8B
		public void Deregister(PortalAwareParticleSystem system)
		{
			this.systems.Remove(system);
		}

		// Token: 0x06002A74 RID: 10868 RVA: 0x0013B99C File Offset: 0x00139B9C
		public void Dispose()
		{
			if (this.disposed)
			{
				return;
			}
			this.disposed = true;
			this.CompleteJobs();
			if (this.commands.IsCreated)
			{
				this.commands.Dispose();
			}
			if (this.intersections.IsCreated)
			{
				this.intersections.Dispose();
			}
			if (this.hits.IsCreated)
			{
				this.hits.Dispose();
			}
			if (this.commandJobs.IsCreated)
			{
				this.commandJobs.Dispose();
			}
			if (this.bloodMeta.IsCreated)
			{
				this.bloodMeta.Dispose();
			}
		}

		// Token: 0x0400348B RID: 13451
		public PortalScene scene;

		// Token: 0x0400348C RID: 13452
		public readonly List<PortalAwareParticleSystem> systems = new List<PortalAwareParticleSystem>();

		// Token: 0x0400348D RID: 13453
		public NativeList<RaycastCommand> commands;

		// Token: 0x0400348E RID: 13454
		public NativeList<IntersectionAndIndex> intersections;

		// Token: 0x0400348F RID: 13455
		public NativeList<RaycastHit> hits;

		// Token: 0x04003490 RID: 13456
		public NativeList<JobHandle> commandJobs;

		// Token: 0x04003491 RID: 13457
		public NativeList<BloodsplatterMetadata> bloodMeta;

		// Token: 0x04003492 RID: 13458
		public JobHandle createBloodHandle;

		// Token: 0x04003493 RID: 13459
		private bool disposed;
	}
}
