using System;
using System.Collections.Generic;
using UnityEngine;

namespace ULTRAKILL.Portal
{
	// Token: 0x0200071D RID: 1821
	public class PortalAwareRendererClone : MonoBehaviour
	{
		// Token: 0x06002BBA RID: 11194 RVA: 0x00145118 File Offset: 0x00143318
		public void SetCollider(Collider collider)
		{
			this.collider = collider;
			this.hasCollider = (collider != null);
		}

		// Token: 0x06002BBB RID: 11195 RVA: 0x0014512E File Offset: 0x0014332E
		public void SetRenderer(Renderer renderer)
		{
			this.renderer = renderer;
			this.hasRenderer = (renderer != null);
		}

		// Token: 0x06002BBC RID: 11196 RVA: 0x00145144 File Offset: 0x00143344
		private void LateUpdate()
		{
			bool activeSelf = this.TargetObject.activeSelf;
			if (this.gameObj.activeSelf != activeSelf)
			{
				this.gameObj.SetActive(activeSelf);
				if (!activeSelf)
				{
					return;
				}
			}
			base.transform.localScale = this.TargetTransform.lossyScale;
			if (this.hasCollider)
			{
				Collider collider;
				if (this.Target.TryGetCollider(out collider) && this.collider != null)
				{
					bool enabled = collider.enabled;
					if (this.collider.enabled != collider.enabled)
					{
						this.collider.enabled = enabled;
					}
					if (enabled)
					{
						this.collider.isTrigger = collider.isTrigger;
					}
				}
				else
				{
					this.hasCollider = false;
				}
			}
			if (this.hasRenderer)
			{
				Renderer renderer;
				if (this.Target.TryGetRenderer(out renderer) && this.renderer != null)
				{
					bool enabled2 = renderer.enabled;
					if (this.renderer.enabled != renderer.enabled)
					{
						this.renderer.enabled = enabled2;
					}
					if (enabled2)
					{
						Material sharedMaterial = renderer.sharedMaterial;
						if (sharedMaterial != this.cachedTargetMaterial)
						{
							this.cachedTargetMaterial = sharedMaterial;
							this.renderer.sharedMaterials = renderer.sharedMaterials;
							PortalAwareRenderer.SetClipPlaneKeyword(this.renderer, true);
						}
						this.renderer.GetPropertyBlock(PortalAwareRendererClone._propertyBlock);
						int num = (int)PortalAwareRendererClone._propertyBlock.GetFloat(ShaderProperties.ClipPlaneCount);
						if (num > 0)
						{
							PortalAwareRendererClone._propertyBlock.GetVectorArray(ShaderProperties.ClipPlanes, PortalAwareRendererClone.tempClipPlanes);
							renderer.GetPropertyBlock(PortalAwareRendererClone._propertyBlock);
							PortalAwareRendererClone._propertyBlock.SetFloat(ShaderProperties.ClipPlaneCount, (float)num);
							PortalAwareRendererClone._propertyBlock.SetVectorArray(ShaderProperties.ClipPlanes, PortalAwareRendererClone.tempClipPlanes);
							this.renderer.SetPropertyBlock(PortalAwareRendererClone._propertyBlock);
						}
						SpriteRenderer spriteRenderer = renderer as SpriteRenderer;
						if (spriteRenderer != null)
						{
							SpriteRenderer spriteRenderer2 = this.renderer as SpriteRenderer;
							if (spriteRenderer2 != null)
							{
								spriteRenderer2.color = spriteRenderer.color;
								spriteRenderer2.sprite = spriteRenderer.sprite;
								return;
							}
						}
					}
				}
				else
				{
					this.hasRenderer = false;
				}
			}
		}

		// Token: 0x06002BBD RID: 11197 RVA: 0x00145350 File Offset: 0x00143550
		private void OnDestroy()
		{
			PortalManagerV2 portalManagerV;
			if (MonoSingleton<PortalManagerV2>.TryGetInstance(out portalManagerV))
			{
				portalManagerV.RemoveTransformAccessPair(base.transform);
			}
			if (this.hasRenderer && this.renderer != null)
			{
				PortalAwareRenderer.SetClipPlaneKeyword(this.renderer, false);
			}
			Object.Destroy(base.gameObject);
		}

		// Token: 0x06002BBE RID: 11198 RVA: 0x0014539F File Offset: 0x0014359F
		private void Awake()
		{
			if (PortalAwareRendererClone._propertyBlock == null)
			{
				PortalAwareRendererClone._propertyBlock = new MaterialPropertyBlock();
			}
			this.gameObj = base.gameObject;
		}

		// Token: 0x040035B6 RID: 13750
		private static readonly List<Vector4> tempClipPlanes = new List<Vector4>();

		// Token: 0x040035B7 RID: 13751
		private static MaterialPropertyBlock _propertyBlock;

		// Token: 0x040035B8 RID: 13752
		public PortalAwareRenderer.Clone Owner;

		// Token: 0x040035B9 RID: 13753
		public PortalAwareRendererTarget Target;

		// Token: 0x040035BA RID: 13754
		public Transform TargetTransform;

		// Token: 0x040035BB RID: 13755
		public GameObject TargetObject;

		// Token: 0x040035BC RID: 13756
		public PortalAwareRenderer PortalAwareRenderer;

		// Token: 0x040035BD RID: 13757
		private Collider collider;

		// Token: 0x040035BE RID: 13758
		private Renderer renderer;

		// Token: 0x040035BF RID: 13759
		private bool hasCollider;

		// Token: 0x040035C0 RID: 13760
		private bool hasRenderer;

		// Token: 0x040035C1 RID: 13761
		private Material cachedTargetMaterial;

		// Token: 0x040035C2 RID: 13762
		private GameObject gameObj;
	}
}
