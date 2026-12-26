using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace ULTRAKILL.Portal
{
	// Token: 0x02000715 RID: 1813
	[DisallowMultipleComponent]
	[RequireComponent(typeof(ParticleSystem))]
	public sealed class PortalAwareParticleSystem : MonoBehaviour
	{
		// Token: 0x06002B7C RID: 11132 RVA: 0x00004B1B File Offset: 0x00002D1B
		private void OnParticleUpdateJobScheduled()
		{
		}

		// Token: 0x06002B7D RID: 11133 RVA: 0x00141CA5 File Offset: 0x0013FEA5
		private void Awake()
		{
			this._system = base.GetComponent<ParticleSystem>();
			this.portalManager = MonoSingleton<PortalManagerV2>.Instance;
			if (!this.blood)
			{
				this.blood = base.GetComponentInChildren<Bloodsplatter>();
			}
		}

		// Token: 0x06002B7E RID: 11134 RVA: 0x00141CD7 File Offset: 0x0013FED7
		private void OnDestroy()
		{
			this.responseHandle.Complete();
		}

		// Token: 0x06002B7F RID: 11135 RVA: 0x00141CE4 File Offset: 0x0013FEE4
		private void OnEnable()
		{
			this.toWorld = Matrix4x4.TRS(this._system.transform.position, this._system.transform.rotation, Vector3.one);
			Matrix4x4.Inverse3DAffine(this.toWorld, Unsafe.As<float4x4, Matrix4x4>(ref this.toLocal));
			this.portalManager.Particles.Register(this);
		}

		// Token: 0x06002B80 RID: 11136 RVA: 0x00141D53 File Offset: 0x0013FF53
		private void OnDisable()
		{
			this.portalManager.Particles.Deregister(this);
		}

		// Token: 0x0400355B RID: 13659
		private const ParticleSystemCustomData CustomDataStream = ParticleSystemCustomData.Custom1;

		// Token: 0x0400355C RID: 13660
		public bool raycastCollision;

		// Token: 0x0400355D RID: 13661
		public Bloodsplatter blood;

		// Token: 0x0400355E RID: 13662
		public ParticleSystem _system;

		// Token: 0x0400355F RID: 13663
		private PortalManagerV2 portalManager;

		// Token: 0x04003560 RID: 13664
		public JobHandle responseHandle;

		// Token: 0x04003561 RID: 13665
		public float4x4 toWorld;

		// Token: 0x04003562 RID: 13666
		public float4x4 toLocal;

		// Token: 0x04003563 RID: 13667
		public NativeArray<float4> trailPositions;

		// Token: 0x04003564 RID: 13668
		private GCHandle gcHandle;
	}
}
