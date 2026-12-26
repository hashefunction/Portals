using System;
using System.Collections.Generic;
using UnityEngine;

namespace ULTRAKILL.Portal
{
	// Token: 0x0200071F RID: 1823
	public class PortalAwareRendererTarget : MonoBehaviour
	{
		// Token: 0x06002BC2 RID: 11202 RVA: 0x001453CA File Offset: 0x001435CA
		public void SetCollider(Collider collider)
		{
			this.collider = collider;
			this.hasCollider = (collider != null);
		}

		// Token: 0x06002BC3 RID: 11203 RVA: 0x001453E0 File Offset: 0x001435E0
		public void SetRenderer(Renderer renderer)
		{
			this.renderer = renderer;
			this.hasRenderer = (renderer != null);
		}

		// Token: 0x06002BC4 RID: 11204 RVA: 0x001453F6 File Offset: 0x001435F6
		public bool TryGetCollider(out Collider collider)
		{
			collider = this.collider;
			return this.hasCollider;
		}

		// Token: 0x06002BC5 RID: 11205 RVA: 0x00145406 File Offset: 0x00143606
		public bool TryGetRenderer(out Renderer renderer)
		{
			renderer = this.renderer;
			return this.hasRenderer;
		}

		// Token: 0x06002BC6 RID: 11206 RVA: 0x00145416 File Offset: 0x00143616
		private void LateUpdate()
		{
			if (this.hasCollider)
			{
				this.hasCollider = (this.collider != null);
			}
			if (this.hasRenderer)
			{
				this.hasRenderer = (this.renderer != null);
			}
		}

		// Token: 0x06002BC7 RID: 11207 RVA: 0x0014544C File Offset: 0x0014364C
		private void OnDestroy()
		{
			PortalManagerV2 portalManagerV;
			bool flag = MonoSingleton<PortalManagerV2>.TryGetInstance(out portalManagerV);
			Renderer renderer;
			if (this.TryGetRenderer(out renderer))
			{
				PortalAwareRenderer.SetClipPlaneKeyword(renderer, false);
			}
			int count = this.Clones.Count;
			for (int i = 0; i < count; i++)
			{
				Transform transform = this.Clones[i];
				if (!(transform == null))
				{
					if (flag)
					{
						portalManagerV.RemoveTransformAccessPair(transform);
					}
					Object.Destroy(transform.gameObject);
				}
			}
		}

		// Token: 0x040035C3 RID: 13763
		public readonly List<Transform> Clones = new List<Transform>();

		// Token: 0x040035C4 RID: 13764
		public PortalAwareRenderer Owner;

		// Token: 0x040035C5 RID: 13765
		private Collider collider;

		// Token: 0x040035C6 RID: 13766
		private Renderer renderer;

		// Token: 0x040035C7 RID: 13767
		private bool hasCollider;

		// Token: 0x040035C8 RID: 13768
		private bool hasRenderer;
	}
}
