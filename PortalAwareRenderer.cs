using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using ULTRAKILL.Portal.Native;
using Unity.Mathematics;
using Unity.Mathematics.Geometry;
using UnityEngine;

namespace ULTRAKILL.Portal
{
	// Token: 0x02000719 RID: 1817
	public class PortalAwareRenderer : MonoBehaviour
	{
		// Token: 0x06002B97 RID: 11159 RVA: 0x0014307C File Offset: 0x0014127C
		public static bool IntersectCachedShapes()
		{
			int num = PortalAwareRenderer.obbVertices.Length;
			int num2 = PortalAwareRenderer.portalVertices.Length;
			int num3 = PortalAwareRenderer.satAxes.Length;
			for (int i = 0; i < num3; i++)
			{
				ref Vector3 ptr = ref PortalAwareRenderer.satAxes[i];
				float num4 = float.MaxValue;
				float num5 = float.MinValue;
				for (int j = 0; j < num; j++)
				{
					float num6 = Vector3.Dot(PortalAwareRenderer.obbVertices[j], ptr);
					if (num6 < num4)
					{
						num4 = num6;
					}
					if (num6 > num5)
					{
						num5 = num6;
					}
				}
				float num7 = float.MaxValue;
				float num8 = float.MinValue;
				for (int k = 0; k < num2; k++)
				{
					float num9 = Vector3.Dot(PortalAwareRenderer.portalVertices[k], ptr);
					if (num9 < num7)
					{
						num7 = num9;
					}
					if (num9 > num8)
					{
						num8 = num9;
					}
				}
				if (num8 < num4 || num5 < num7 || num4 > num8 || num7 > num5)
				{
					return false;
				}
			}
			return true;
		}

		// Token: 0x06002B98 RID: 11160 RVA: 0x00143174 File Offset: 0x00141374
		public static void CacheBoneVertices(BoxCollider coll, PortalAwareRenderer.SkinnedMeshBone bone)
		{
			Transform transform = coll.transform;
			Vector3 lossyScale = transform.lossyScale;
			Vector3 vector = new Vector3(coll.size.x * lossyScale.x, coll.size.y * lossyScale.y, coll.size.z * lossyScale.z);
			Vector3 vector2 = coll.center;
			if (bone.ChildCount == 1)
			{
				Vector3 vector3 = coll.transform.localPosition - bone.BaseOffset;
				vector3.x *= lossyScale.x;
				vector3.y *= lossyScale.y;
				vector3.z *= lossyScale.z;
				vector2 -= vector3 * 0.5f;
				vector.x += Mathf.Abs(vector3.x);
				vector.y += Mathf.Abs(vector3.y);
				vector.z += Mathf.Abs(vector3.z);
			}
			vector2 = transform.TransformPoint(vector2);
			Vector3 vector4 = 0.5f * vector.y * transform.up;
			Vector3 vector5 = 0.5f * vector.x * transform.right;
			Vector3 vector6 = 0.5f * vector.z * transform.forward;
			PortalAwareRenderer.CacheBoxVertices(ref vector2, ref vector4, ref vector5, ref vector6);
		}

		// Token: 0x06002B99 RID: 11161 RVA: 0x001432E4 File Offset: 0x001414E4
		public static void CacheBoundsVertices(ref Vector3 center, ref Vector3 extents)
		{
			Vector3 vector = new Vector3(0f, extents.y, 0f);
			Vector3 vector2 = new Vector3(extents.x, 0f, 0f);
			Vector3 vector3 = new Vector3(0f, 0f, extents.z);
			PortalAwareRenderer.CacheBoxVertices(ref center, ref vector, ref vector2, ref vector3);
		}

		// Token: 0x06002B9A RID: 11162 RVA: 0x00143344 File Offset: 0x00141544
		public static void CacheBoxVertices(ref Vector3 center, ref Vector3 up, ref Vector3 right, ref Vector3 forward)
		{
			Vector3[] array = PortalAwareRenderer.obbVertices;
			int num = 0;
			ref Vector3 ptr = ref PortalAwareRenderer.obbVertices[1];
			ref Vector3 ptr2 = ref PortalAwareRenderer.obbVertices[2];
			ref Vector3 ptr3 = ref PortalAwareRenderer.obbVertices[3];
			ref Vector3 ptr4 = ref PortalAwareRenderer.obbVertices[4];
			ref Vector3 ptr5 = ref PortalAwareRenderer.obbVertices[5];
			ref Vector3 ptr6 = ref PortalAwareRenderer.obbVertices[6];
			ref Vector3 ptr7 = ref PortalAwareRenderer.obbVertices[7];
			array[num].x = center.x + right.x + up.x + forward.x;
			array[num].y = center.y + right.y + up.y + forward.y;
			array[num].z = center.z + right.z + up.z + forward.z;
			ptr.x = center.x + right.x + up.x - forward.x;
			ptr.y = center.y + right.y + up.y - forward.y;
			ptr.z = center.z + right.z + up.z - forward.z;
			ptr2.x = center.x + right.x - up.x + forward.x;
			ptr2.y = center.y + right.y - up.y + forward.y;
			ptr2.z = center.z + right.z - up.z + forward.z;
			ptr3.x = center.x + right.x - up.x - forward.x;
			ptr3.y = center.y + right.y - up.y - forward.y;
			ptr3.z = center.z + right.z - up.z - forward.z;
			ptr4.x = center.x - right.x + up.x + forward.x;
			ptr4.y = center.y - right.y + up.y + forward.y;
			ptr4.z = center.z - right.z + up.z + forward.z;
			ptr5.x = center.x - right.x + up.x - forward.x;
			ptr5.y = center.y - right.y + up.y - forward.y;
			ptr5.z = center.z - right.z + up.z - forward.z;
			ptr6.x = center.x - right.x - up.x + forward.x;
			ptr6.y = center.y - right.y - up.y + forward.y;
			ptr6.z = center.z - right.z - up.z + forward.z;
			ptr7.x = center.x - right.x - up.x - forward.x;
			ptr7.y = center.y - right.y - up.y - forward.y;
			ptr7.z = center.z - right.z - up.z - forward.z;
			PortalAwareRenderer.satAxes[3] = up;
			PortalAwareRenderer.satAxes[4] = right;
			PortalAwareRenderer.satAxes[5] = forward;
		}

		// Token: 0x06002B9B RID: 11163 RVA: 0x00143708 File Offset: 0x00141908
		public static void CachePortalVertices(in NativePortal portal)
		{
			PortalAwareRenderer.portalVertices[0] = portal.v0Managed;
			PortalAwareRenderer.portalVertices[1] = portal.v1Managed;
			PortalAwareRenderer.portalVertices[2] = portal.v2Managed;
			PortalAwareRenderer.portalVertices[3] = portal.v3Managed;
			NativePortalTransform transform = portal.transform;
			PortalAwareRenderer.satAxes[0] = transform.upManaged;
			PortalAwareRenderer.satAxes[1] = transform.rightManaged;
			PortalAwareRenderer.satAxes[2] = transform.forwardManaged;
		}

		// Token: 0x06002B9C RID: 11164 RVA: 0x00143798 File Offset: 0x00141998
		public static void SetClipPlaneKeyword(Renderer renderer, bool enabled)
		{
			renderer.GetSharedMaterials(PortalAwareRenderer.reusableMaterials);
			int count = PortalAwareRenderer.reusableMaterials.Count;
			for (int i = 0; i < count; i++)
			{
				PortalAwareRenderer.SetClipPlaneKeyword(PortalAwareRenderer.reusableMaterials[i], enabled);
			}
			PortalAwareRenderer.reusableMaterials.Clear();
		}

		// Token: 0x06002B9D RID: 11165 RVA: 0x001437E2 File Offset: 0x001419E2
		public static void SetClipPlaneKeyword(Material material, bool enabled)
		{
			if (!material)
			{
				return;
			}
			if (enabled)
			{
				material.EnableKeyword("PORTAL_CLIP_PLANE");
				return;
			}
			material.DisableKeyword("PORTAL_CLIP_PLANE");
		}

		// Token: 0x06002B9E RID: 11166 RVA: 0x00143808 File Offset: 0x00141A08
		public void SetPortalHandleFilter(Func<PortalAwareRenderer, PortalHandle, bool> filter)
		{
			this.portalHandleFilter = filter;
			foreach (PortalAwareRenderer.Clone clone in this.clones)
			{
				if (!(clone.PortalAwareRenderer == null))
				{
					clone.PortalAwareRenderer.SetPortalHandleFilter(filter);
				}
			}
		}

		// Token: 0x06002B9F RID: 11167 RVA: 0x00143878 File Offset: 0x00141A78
		public void ClearPortalHandleFilter()
		{
			this.portalHandleFilter = null;
			foreach (PortalAwareRenderer.Clone clone in this.clones)
			{
				if (!(clone.PortalAwareRenderer == null))
				{
					clone.PortalAwareRenderer.ClearPortalHandleFilter();
				}
			}
		}

		// Token: 0x06002BA0 RID: 11168 RVA: 0x001438E4 File Offset: 0x00141AE4
		public void SetBoundsOverride(Bounds bounds)
		{
			this.boundsOverride = new Bounds?(bounds);
		}

		// Token: 0x06002BA1 RID: 11169 RVA: 0x001438F2 File Offset: 0x00141AF2
		public void ClearBoundsOverride()
		{
			this.boundsOverride = null;
		}

		// Token: 0x06002BA2 RID: 11170 RVA: 0x00143900 File Offset: 0x00141B00
		private void RecursiveFindTargets(Transform targetObj)
		{
			this.targetObjects.Add(targetObj);
			targetObj.GetOrAddComponent<PortalAwareRendererTarget>().Owner = this;
			foreach (object obj in targetObj)
			{
				Transform targetObj2 = (Transform)obj;
				this.RecursiveFindTargets(targetObj2);
			}
		}

		// Token: 0x06002BA3 RID: 11171 RVA: 0x0014396C File Offset: 0x00141B6C
		private void RecursiveClone(PortalAwareRenderer.Clone clone, Transform targetTransform)
		{
			GameObject gameObject = targetTransform.gameObject;
			GroundCheckEnemy groundCheckEnemy;
			if (gameObject.TryGetComponent<GroundCheckEnemy>(out groundCheckEnemy))
			{
				return;
			}
			Vector3 localPosition;
			Quaternion localRotation;
			targetTransform.GetLocalPositionAndRotation(out localPosition, out localRotation);
			Transform transform = new GameObject(gameObject.name).transform;
			transform.SetLocalPositionAndRotation(localPosition, localRotation);
			transform.localScale = targetTransform.localScale;
			transform.gameObject.SetActive(gameObject.activeInHierarchy);
			transform.gameObject.layer = gameObject.layer;
			transform.gameObject.tag = gameObject.tag;
			transform.parent = clone.Transform;
			clone.ObjectsLookup[targetTransform] = transform;
			PortalAwareRendererTarget orAddComponent = gameObject.GetOrAddComponent<PortalAwareRendererTarget>();
			orAddComponent.Clones.Add(transform);
			PortalAwareRendererClone portalAwareRendererClone = transform.gameObject.AddComponent<PortalAwareRendererClone>();
			portalAwareRendererClone.Owner = clone;
			portalAwareRendererClone.Target = orAddComponent;
			portalAwareRendererClone.TargetTransform = targetTransform;
			portalAwareRendererClone.TargetObject = gameObject;
			portalAwareRendererClone.PortalAwareRenderer = this;
			PortalAwareRenderer.targetLookup[targetTransform] = transform;
			foreach (object obj in targetTransform)
			{
				Transform targetTransform2 = (Transform)obj;
				this.RecursiveClone(clone, targetTransform2);
			}
		}

		// Token: 0x06002BA4 RID: 11172 RVA: 0x00143AA8 File Offset: 0x00141CA8
		private unsafe int GetIntersectingPortals(List<PortalHandle> portalHandles)
		{
			if (portalHandles == null)
			{
				throw new ArgumentNullException("portalHandles");
			}
			portalHandles.Clear();
			PortalAwareRenderer.clipPlanePortalHandles.Clear();
			this.clipPlaneCount = 0;
			PortalScene scene = MonoSingleton<PortalManagerV2>.Instance.Scene;
			Bounds bounds = this.boundsOverride ?? RendererUtility.GetBounds<Renderer>(this.targetRenderers, true, this.targetRenderersToIgnore);
			Vector3 center = bounds.center;
			Vector3 extents = bounds.extents;
			Bounds bounds2 = this.boundsOverride ?? RendererUtility.GetBounds<Renderer>(this.targetRenderers, !this.useAdvancedSkinnedBoundsCheck, this.targetRenderersToIgnore);
			Vector3 center2 = bounds2.center;
			Vector3 extents2 = bounds2.extents;
			bool flag = this.portalHandleFilter != null;
			float num = 1.4142135f * Mathf.Max(Mathf.Max(extents.x, extents.y), extents.z);
			float num2 = num * num;
			PortalAwareRenderer.portalSortCenter = this.cachedTransform.position;
			if (!this.hasParent)
			{
				PortalAwareRenderer.parentPortalHashCodes.Clear();
			}
			Vector3 vector = default(Vector3);
			this.nativeScene = scene.nativeScene;
			foreach (NativePortal nativePortal in this.nativeScene.portals)
			{
				Unity.Mathematics.Geometry.Plane plane = nativePortal.plane;
				PortalHandle handle = nativePortal.handle;
				if (plane.SignedDistanceToPoint(PortalAwareRenderer.portalSortCenter) <= 0f || num < 20f)
				{
					float3 center3 = nativePortal.transform.center;
					float num3 = math.max(nativePortal.dimensions.x, nativePortal.dimensions.y);
					float num4 = num3 * num3;
					vector.x = center3.x - center.x;
					vector.y = center3.y - center.y;
					vector.z = center3.z - center.z;
					if (vector.sqrMagnitude - num2 <= num4 && (this.objectType != PortalAwareRenderer.ObjectType.Enemy || (nativePortal.travellerFlags & PortalTravellerFlags.Enemy) == PortalTravellerFlags.Enemy) && (this.objectType != PortalAwareRenderer.ObjectType.Player || (nativePortal.travellerFlags & PortalTravellerFlags.Player) == PortalTravellerFlags.Player) && !PortalAwareRenderer.parentPortalHashCodes.Contains(handle.PackedKey) && (!flag || this.portalHandleFilter(this, handle)))
					{
						PortalAwareRenderer.CachePortalVertices(nativePortal);
						PortalAwareRenderer.CacheBoundsVertices(ref center2, ref extents2);
						bool flag2 = PortalAwareRenderer.IntersectCachedShapes();
						if (!flag2 && this.useAdvancedSkinnedBoundsCheck && this.smrBoundingBones != null)
						{
							int count = this.smrBoundingBones.Count;
							for (int i = 0; i < count; i++)
							{
								PortalAwareRenderer.SkinnedMeshBone skinnedMeshBone = this.smrBoundingBones[i];
								BoxCollider collider = skinnedMeshBone.Collider;
								if (collider.gameObject.activeInHierarchy)
								{
									LateCopyPositionAndRotation lateCopyPositionAndRotation;
									if (skinnedMeshBone.TryGetLCPR(out lateCopyPositionAndRotation))
									{
										lateCopyPositionAndRotation.ManualUpdate();
									}
									PortalAwareRenderer.CacheBoneVertices(collider, skinnedMeshBone);
									flag2 |= PortalAwareRenderer.IntersectCachedShapes();
									if (flag2)
									{
										break;
									}
								}
							}
						}
						if (flag2)
						{
							portalHandles.Add(nativePortal.handle);
							PortalAwareRenderer.parentPortalHashCodes.Add(handle.PackedKey);
							PortalAwareRenderer.parentPortalHashCodes.Add(handle.Reverse().PackedKey);
						}
					}
				}
			}
			this.nativeScene = MonoSingleton<PortalManagerV2>.Instance.Scene.nativeScene;
			portalHandles.Sort(delegate(PortalHandle a, PortalHandle b)
			{
				Vector3 centerManaged = this.nativeScene.LookupPortal(a).transform.centerManaged;
				Vector3 centerManaged2 = this.nativeScene.LookupPortal(b).transform.centerManaged;
				float num5 = Vector3.SqrMagnitude(centerManaged - PortalAwareRenderer.portalSortCenter);
				float value = Vector3.SqrMagnitude(centerManaged2 - PortalAwareRenderer.portalSortCenter);
				return num5.CompareTo(value);
			});
			if (this.hasParent && this.parentPortalHandle.IsValid())
			{
				NativePortal nativePortal2 = *this.nativeScene.LookupPortal(this.parentPortalHandle);
				if (nativePortal2.renderData.clippingMethod != PortalClippingMethod.None)
				{
					PortalAwareRenderer.targetClipPlanes[this.clipPlaneCount] = nativePortal2.plane.NormalAndDistance;
					this.clipPlaneCount++;
				}
			}
			int count2 = portalHandles.Count;
			for (int j = 0; j < count2; j++)
			{
				PortalHandle portalHandle = portalHandles[j];
				if (!PortalAwareRenderer.clipPlanePortalHandles.Contains(portalHandle) && !(portalHandle == this.parentPortalHandle))
				{
					NativePortal nativePortal3 = *this.nativeScene.LookupPortal(portalHandle);
					if (nativePortal3.renderData.clippingMethod != PortalClippingMethod.None)
					{
						if (this.clipPlaneCount >= 3)
						{
							break;
						}
						PortalAwareRenderer.targetClipPlanes[this.clipPlaneCount] = nativePortal3.plane.NormalAndDistance;
						this.clipPlaneCount++;
						PortalAwareRenderer.clipPlanePortalHandles.Add(portalHandle.Reverse());
					}
				}
			}
			return portalHandles.Count;
		}

		// Token: 0x06002BA5 RID: 11173 RVA: 0x00143F64 File Offset: 0x00142164
		private void LateUpdate()
		{
			this.Think(!this.hasParent);
		}

		// Token: 0x06002BA6 RID: 11174 RVA: 0x00143F78 File Offset: 0x00142178
		private unsafe void Think(bool allowChildUpdates = false)
		{
			PortalScene scene = MonoSingleton<PortalManagerV2>.Instance.Scene;
			NativePortalScene nativePortalScene = scene.nativeScene;
			if (scene.nativeScene.portals.Length <= 0)
			{
				return;
			}
			if (this.hasParent)
			{
				if (!allowChildUpdates)
				{
					return;
				}
				if (!this.parent || !this.parent.gameObject.activeInHierarchy)
				{
					Object.Destroy(base.gameObject);
					return;
				}
			}
			this.TryInitializeTargets();
			for (int i = this.targetRenderers.Count - 1; i >= 0; i--)
			{
				if (!this.targetRenderers[i])
				{
					this.targetRenderers.RemoveAt(i);
				}
			}
			int intersectingPortals = this.GetIntersectingPortals(this.activeHandles);
			for (int j = this.targetRenderers.Count - 1; j >= 0; j--)
			{
				Renderer renderer = this.targetRenderers[j];
				if (renderer.enabled && renderer.gameObject.activeInHierarchy)
				{
					PortalAwareRenderer.SetClipPlaneKeyword(renderer, true);
					renderer.GetPropertyBlock(PortalAwareRenderer._propertyBlock);
					PortalAwareRenderer._propertyBlock.SetFloat(ShaderProperties.ClipPlaneCount, (float)this.clipPlaneCount);
					PortalAwareRenderer._propertyBlock.SetVectorArray(ShaderProperties.ClipPlanes, PortalAwareRenderer.targetClipPlanes);
					renderer.SetPropertyBlock(PortalAwareRenderer._propertyBlock);
				}
			}
			if (intersectingPortals == 0)
			{
				this.DeactivateClones();
				return;
			}
			this.EnsureClones(intersectingPortals);
			Vector3 forward = this.cachedTransform.forward;
			Vector3 up = this.cachedTransform.up;
			Vector3 point;
			Quaternion rotation;
			this.cachedTransform.GetPositionAndRotation(out point, out rotation);
			int count = this.clones.Count;
			for (int k = 0; k < count; k++)
			{
				PortalAwareRenderer.Clone clone = this.clones[k];
				if (clone.GameObject.activeSelf)
				{
					PortalHandle value = this.activeHandles[k];
					NativePortal nativePortal = *nativePortalScene.LookupPortal(value);
					clone.SetPortalHandle(new PortalHandle?(value));
					ref Matrix4x4 ptr = ref Unsafe.As<float4x4, Matrix4x4>(ref nativePortal.travelMatrix);
					Vector3 forward2 = ptr.MultiplyVector(forward);
					Vector3 upwards = ptr.MultiplyVector(up);
					Quaternion rotation2 = Quaternion.LookRotation(forward2, upwards) * Quaternion.Inverse(rotation);
					Vector3 a = ptr.MultiplyPoint3x4(point);
					clone.Transform.SetPositionAndRotation(a - rotation2 * point, rotation2);
					clone.PortalAwareRenderer.parentPortalHandle = value.Reverse();
					clone.PortalAwareRenderer.Think(true);
				}
			}
		}

		// Token: 0x06002BA7 RID: 11175 RVA: 0x001441E4 File Offset: 0x001423E4
		private void DeactivateClones()
		{
			if (this.activeCloneCount == 0)
			{
				return;
			}
			int count = this.clones.Count;
			if (count == 0)
			{
				return;
			}
			int count2 = this.targetRenderers.Count;
			for (int i = 0; i < count2; i++)
			{
				Renderer renderer = this.targetRenderers[i];
				if (!(renderer == null))
				{
					ParticleSystemRenderer particleSystemRenderer = renderer as ParticleSystemRenderer;
					if (particleSystemRenderer != null)
					{
						particleSystemRenderer.GetComponent<ParticleSystem>().main.cullingMode = ParticleSystemCullingMode.PauseAndCatchup;
						particleSystemRenderer.forceRenderingOff = false;
					}
					PortalAwareRenderer.SetClipPlaneKeyword(renderer, false);
					renderer.GetPropertyBlock(PortalAwareRenderer._propertyBlock);
					PortalAwareRenderer._propertyBlock.SetFloat(ShaderProperties.ClipPlaneCount, 0f);
					renderer.SetPropertyBlock(PortalAwareRenderer._propertyBlock);
				}
			}
			for (int j = 0; j < count; j++)
			{
				this.DeactivateClone(this.clones[j]);
			}
		}

		// Token: 0x06002BA8 RID: 11176 RVA: 0x001442B8 File Offset: 0x001424B8
		private void ActivateClone(PortalAwareRenderer.Clone clone)
		{
			if (clone.GameObject.activeSelf)
			{
				return;
			}
			clone.GameObject.SetActive(true);
			PortalManagerV2 portalManagerV;
			if (MonoSingleton<PortalManagerV2>.TryGetInstance(out portalManagerV))
			{
				int count = this.targetObjects.Count;
				for (int i = 1; i < count; i++)
				{
					Transform transform = this.targetObjects[i];
					Transform transform2;
					if (!(transform == null) && clone.ObjectsLookup.TryGetValue(transform, out transform2) && !(transform2 == null))
					{
						portalManagerV.AddTransformAccessPair(transform2, transform);
					}
				}
			}
			this.activeCloneCount++;
		}

		// Token: 0x06002BA9 RID: 11177 RVA: 0x00144348 File Offset: 0x00142548
		private void DeactivateClone(PortalAwareRenderer.Clone clone)
		{
			clone.SetPortalHandle(null);
			if (!clone.GameObject.activeSelf)
			{
				return;
			}
			clone.GameObject.SetActive(false);
			PortalManagerV2 instance = MonoSingleton<PortalManagerV2>.Instance;
			if (instance != null)
			{
				int count = this.targetObjects.Count;
				for (int i = 1; i < count; i++)
				{
					Transform transform = this.targetObjects[i];
					Transform transform2;
					if (!(transform == null) && clone.ObjectsLookup.TryGetValue(transform, out transform2) && !(transform2 == null))
					{
						instance.RemoveTransformAccessPair(transform2);
					}
				}
			}
			this.activeCloneCount--;
		}

		// Token: 0x06002BAA RID: 11178 RVA: 0x001443F0 File Offset: 0x001425F0
		private void Cleanup()
		{
			this.parentPortalHandle = PortalHandle.None;
			int count = this.clones.Count;
			for (int i = 0; i < count; i++)
			{
				PortalAwareRenderer.Clone clone = this.clones[i];
				if (clone != null && !(clone.GameObject == null))
				{
					Object.Destroy(clone.GameObject);
				}
			}
			this.clones.Clear();
			this.activeCloneCount = 0;
		}

		// Token: 0x06002BAB RID: 11179 RVA: 0x0014445B File Offset: 0x0014265B
		private void OnDisable()
		{
			this.Cleanup();
			if (this.hasParent && (this.parent == null || !this.parent.gameObject.activeInHierarchy))
			{
				Object.Destroy(base.gameObject);
			}
		}

		// Token: 0x06002BAC RID: 11180 RVA: 0x00144498 File Offset: 0x00142698
		private void OnDestroy()
		{
			this.Cleanup();
			if (this.hasParent && this.parent != null)
			{
				for (int i = this.parent.clones.Count - 1; i >= 0; i--)
				{
					if (this.parent.clones[i].GameObject == base.gameObject)
					{
						this.parent.clones.RemoveAt(i);
						return;
					}
				}
			}
		}

		// Token: 0x06002BAD RID: 11181 RVA: 0x00144514 File Offset: 0x00142714
		private void EnsureClones(int desiredCloneCount)
		{
			int num = desiredCloneCount - this.clones.Count;
			for (int i = 0; i < num; i++)
			{
				this.CreateClone();
			}
			int count = this.clones.Count;
			for (int j = 0; j < count; j++)
			{
				PortalAwareRenderer.Clone clone = this.clones[j];
				if (j < desiredCloneCount)
				{
					this.ActivateClone(clone);
				}
				else
				{
					this.DeactivateClone(clone);
				}
			}
		}

		// Token: 0x06002BAE RID: 11182 RVA: 0x00144580 File Offset: 0x00142780
		private PortalAwareRenderer.Clone CreateClone()
		{
			GameObject gameObject = new GameObject(base.name);
			PortalAwareRenderer.Clone clone = new PortalAwareRenderer.Clone
			{
				GameObject = gameObject,
				Transform = gameObject.transform
			};
			this.RecursiveClone(clone, base.transform);
			int count = this.targetObjects.Count;
			for (int i = 0; i < count; i++)
			{
				Transform transform = this.targetObjects[i];
				Transform transform2;
				PortalAwareRendererClone portalAwareRendererClone;
				if (!(transform == null) && clone.ObjectsLookup.TryGetValue(transform, out transform2) && !(transform2 == null) && !(clone.GameObject == null) && transform2.TryGetComponent<PortalAwareRendererClone>(out portalAwareRendererClone))
				{
					PortalAwareRendererIgnore portalAwareRendererIgnore;
					if (transform.TryGetComponent<PortalAwareRendererIgnore>(out portalAwareRendererIgnore))
					{
						transform2.gameObject.AddComponent<PortalAwareRendererIgnore>();
					}
					Renderer renderer;
					if (transform.TryGetComponent<Renderer>(out renderer))
					{
						ParticleSystemRenderer particleSystemRenderer = renderer as ParticleSystemRenderer;
						if (particleSystemRenderer == null)
						{
							MeshRenderer meshRenderer = renderer as MeshRenderer;
							if (meshRenderer == null)
							{
								SkinnedMeshRenderer skinnedMeshRenderer = renderer as SkinnedMeshRenderer;
								Transform rootBone;
								if (skinnedMeshRenderer == null)
								{
									SpriteRenderer spriteRenderer = renderer as SpriteRenderer;
									if (spriteRenderer != null)
									{
										SpriteRenderer orAddComponent = transform2.GetOrAddComponent<SpriteRenderer>();
										portalAwareRendererClone.SetRenderer(orAddComponent);
										orAddComponent.sprite = spriteRenderer.sprite;
										spriteRenderer.GetSharedMaterials(PortalAwareRenderer.reusableMaterials);
										orAddComponent.SetSharedMaterials(PortalAwareRenderer.reusableMaterials);
										PortalAwareRenderer.reusableMaterials.Clear();
										orAddComponent.color = spriteRenderer.color;
										orAddComponent.flipX = spriteRenderer.flipX;
										orAddComponent.flipY = spriteRenderer.flipY;
										orAddComponent.drawMode = spriteRenderer.drawMode;
										orAddComponent.size = spriteRenderer.size;
										orAddComponent.tileMode = spriteRenderer.tileMode;
										orAddComponent.adaptiveModeThreshold = spriteRenderer.adaptiveModeThreshold;
										orAddComponent.spriteSortPoint = spriteRenderer.spriteSortPoint;
										orAddComponent.sortingLayerID = spriteRenderer.sortingLayerID;
										orAddComponent.sortingOrder = spriteRenderer.sortingOrder;
										orAddComponent.maskInteraction = spriteRenderer.maskInteraction;
									}
								}
								else if (!(skinnedMeshRenderer.rootBone == null) && PortalAwareRenderer.targetLookup.TryGetValue(skinnedMeshRenderer.rootBone, out rootBone))
								{
									SkinnedMeshRenderer orAddComponent2 = transform2.GetOrAddComponent<SkinnedMeshRenderer>();
									portalAwareRendererClone.SetRenderer(orAddComponent2);
									orAddComponent2.localBounds = skinnedMeshRenderer.localBounds;
									orAddComponent2.quality = skinnedMeshRenderer.quality;
									orAddComponent2.updateWhenOffscreen = skinnedMeshRenderer.updateWhenOffscreen;
									orAddComponent2.sharedMesh = skinnedMeshRenderer.sharedMesh;
									skinnedMeshRenderer.GetSharedMaterials(PortalAwareRenderer.reusableMaterials);
									orAddComponent2.SetSharedMaterials(PortalAwareRenderer.reusableMaterials);
									PortalAwareRenderer.reusableMaterials.Clear();
									Transform[] bones = skinnedMeshRenderer.bones;
									int num = bones.Length;
									Transform[] array = new Transform[num];
									for (int j = 0; j < num; j++)
									{
										Transform transform3 = bones[j];
										Transform transform4;
										if (transform3 != null && PortalAwareRenderer.targetLookup.TryGetValue(transform3, out transform4))
										{
											array[j] = transform4;
										}
									}
									orAddComponent2.rootBone = rootBone;
									orAddComponent2.bones = array;
								}
							}
							else
							{
								MeshFilter orAddComponent3 = transform2.GetOrAddComponent<MeshFilter>();
								MeshFilter meshFilter;
								if (meshRenderer.TryGetComponent<MeshFilter>(out meshFilter))
								{
									orAddComponent3.sharedMesh = meshFilter.sharedMesh;
								}
								MeshRenderer orAddComponent4 = transform2.GetOrAddComponent<MeshRenderer>();
								portalAwareRendererClone.SetRenderer(orAddComponent4);
								meshRenderer.GetSharedMaterials(PortalAwareRenderer.reusableMaterials);
								orAddComponent4.SetSharedMaterials(PortalAwareRenderer.reusableMaterials);
								PortalAwareRenderer.reusableMaterials.Clear();
							}
						}
						else
						{
							if (particleSystemRenderer.TryGetComponent<PortalAwareRendererIgnore>(out portalAwareRendererIgnore))
							{
								goto IL_54F;
							}
							PortalAwareParticleSystem portalAwareParticleSystem;
							if (!particleSystemRenderer.gameObject.TryGetComponent<PortalAwareParticleSystem>(out portalAwareParticleSystem))
							{
								particleSystemRenderer.gameObject.AddComponent<PortalAwareParticleSystem>();
							}
						}
					}
					Collider collider;
					if (transform.TryGetComponent<Collider>(out collider))
					{
						EnemyIdentifierIdentifier enemyIdentifierIdentifier;
						EnemyIdentifier eid;
						if (transform.TryGetComponent<EnemyIdentifierIdentifier>(out enemyIdentifierIdentifier))
						{
							transform2.gameObject.AddComponent<EnemyIdentifierIdentifier>().eid = enemyIdentifierIdentifier.eid;
						}
						else if (transform.TryGetComponent<EnemyIdentifier>(out eid))
						{
							transform2.gameObject.AddComponent<EnemyIdentifierIdentifier>().eid = eid;
						}
						SphereCollider sphereCollider = collider as SphereCollider;
						if (sphereCollider == null)
						{
							BoxCollider boxCollider = collider as BoxCollider;
							if (boxCollider == null)
							{
								CapsuleCollider capsuleCollider = collider as CapsuleCollider;
								if (capsuleCollider == null)
								{
									MeshCollider meshCollider = collider as MeshCollider;
									if (meshCollider != null)
									{
										MeshCollider meshCollider2 = transform2.gameObject.AddComponent<MeshCollider>();
										meshCollider2.convex = meshCollider.convex;
										meshCollider2.sharedMaterial = meshCollider.sharedMaterial;
										meshCollider2.sharedMesh = meshCollider.sharedMesh;
										portalAwareRendererClone.SetCollider(meshCollider2);
										Physics.IgnoreCollision(collider, meshCollider2);
									}
								}
								else
								{
									CapsuleCollider capsuleCollider2 = transform2.gameObject.AddComponent<CapsuleCollider>();
									capsuleCollider2.isTrigger = capsuleCollider.isTrigger;
									capsuleCollider2.center = capsuleCollider.center;
									capsuleCollider2.radius = capsuleCollider.radius;
									capsuleCollider2.height = capsuleCollider.height;
									capsuleCollider2.direction = capsuleCollider.direction;
									portalAwareRendererClone.SetCollider(capsuleCollider2);
									Physics.IgnoreCollision(collider, capsuleCollider2);
								}
							}
							else
							{
								BoxCollider boxCollider2 = transform2.gameObject.AddComponent<BoxCollider>();
								boxCollider2.isTrigger = boxCollider.isTrigger;
								boxCollider2.center = boxCollider.center;
								boxCollider2.size = boxCollider.size;
								portalAwareRendererClone.SetCollider(boxCollider2);
								Physics.IgnoreCollision(collider, boxCollider2);
							}
						}
						else
						{
							SphereCollider sphereCollider2 = transform2.gameObject.AddComponent<SphereCollider>();
							sphereCollider2.isTrigger = sphereCollider.isTrigger;
							sphereCollider2.center = sphereCollider.center;
							sphereCollider2.radius = sphereCollider.radius;
							portalAwareRendererClone.SetCollider(sphereCollider2);
							Physics.IgnoreCollision(collider, sphereCollider2);
						}
					}
				}
				IL_54F:;
			}
			Collider[] componentsInChildren = base.GetComponentsInChildren<Collider>(true);
			Collider[] componentsInChildren2 = clone.GameObject.GetComponentsInChildren<Collider>(true);
			foreach (Collider collider2 in componentsInChildren)
			{
				foreach (Collider collider3 in componentsInChildren2)
				{
					if (collider2 && collider3 && collider2 != collider3)
					{
						Physics.IgnoreCollision(collider2, collider3, true);
					}
				}
			}
			PortalAwareRenderer.targetLookup.Clear();
			clone.GameObject.SetActive(false);
			PortalAwareRenderer portalAwareRenderer = clone.GameObject.AddComponent<PortalAwareRenderer>();
			portalAwareRenderer.hasParent = true;
			portalAwareRenderer.parent = this;
			portalAwareRenderer.portalHandleFilter = this.portalHandleFilter;
			clone.PortalAwareRenderer = portalAwareRenderer;
			this.clones.Add(clone);
			return clone;
		}

		// Token: 0x06002BAF RID: 11183 RVA: 0x00144BB4 File Offset: 0x00142DB4
		private void Awake()
		{
			PortalManagerV2 portalManagerV;
			if (!MonoSingleton<PortalManagerV2>.TryGetInstance(out portalManagerV))
			{
				Object.Destroy(this);
				return;
			}
			if (PortalAwareRenderer._propertyBlock == null)
			{
				PortalAwareRenderer._propertyBlock = new MaterialPropertyBlock();
			}
			this.parentPortalHandle = PortalHandle.None;
			EnemyScript enemyScript;
			if (this.objectType == PortalAwareRenderer.ObjectType.Undefined && base.TryGetComponent<EnemyScript>(out enemyScript))
			{
				this.objectType = PortalAwareRenderer.ObjectType.Enemy;
			}
			this.cachedTransform = base.transform;
		}

		// Token: 0x06002BB0 RID: 11184 RVA: 0x00144C14 File Offset: 0x00142E14
		private void TryInitializeTargets()
		{
			if (this.initializedTargets)
			{
				return;
			}
			this.initializedTargets = true;
			this.RecursiveFindTargets(base.transform);
			int count = this.targetObjects.Count;
			for (int i = 0; i < count; i++)
			{
				Transform transform = this.targetObjects[i];
				PortalAwareRendererTarget portalAwareRendererTarget;
				if (!(transform == null) && transform.TryGetComponent<PortalAwareRendererTarget>(out portalAwareRendererTarget))
				{
					Renderer renderer;
					if (transform.TryGetComponent<Renderer>(out renderer))
					{
						SkinnedMeshRenderer skinnedMeshRenderer = renderer as SkinnedMeshRenderer;
						if (skinnedMeshRenderer == null)
						{
							if (renderer is MeshRenderer || renderer is ParticleSystemRenderer || renderer is SpriteRenderer)
							{
								this.targetRenderers.Add(renderer);
								portalAwareRendererTarget.SetRenderer(renderer);
							}
						}
						else
						{
							if (this.useAdvancedSkinnedBoundsCheck)
							{
								Transform[] bones = skinnedMeshRenderer.bones;
								Bounds[] array = new Bounds[bones.Length];
								ArmatureUtility.ComputeLocalBounds(skinnedMeshRenderer.sharedMesh, array);
								for (int j = 0; j < bones.Length; j++)
								{
									BoxCollider boxCollider = bones[j].gameObject.AddComponent<BoxCollider>();
									boxCollider.center = array[j].center;
									boxCollider.size = array[j].size;
									boxCollider.enabled = false;
									int num = 0;
									foreach (object obj in bones[j])
									{
										Transform value = (Transform)obj;
										if (bones.Contains(value))
										{
											num++;
										}
									}
									if (this.smrBoundingBones == null)
									{
										this.smrBoundingBones = new List<PortalAwareRenderer.SkinnedMeshBone>();
									}
									this.smrBoundingBones.Add(new PortalAwareRenderer.SkinnedMeshBone(boxCollider, num));
								}
							}
							this.targetRenderers.Add(renderer);
							portalAwareRendererTarget.SetRenderer(renderer);
						}
						PortalAwareRendererIgnore portalAwareRendererIgnore;
						if (transform.TryGetComponent<PortalAwareRendererIgnore>(out portalAwareRendererIgnore) || renderer is ParticleSystemRenderer)
						{
							if (this.targetRenderersToIgnore == null)
							{
								this.targetRenderersToIgnore = new HashSet<Renderer>();
							}
							this.targetRenderersToIgnore.Add(renderer);
						}
					}
					Collider collider;
					if (transform.TryGetComponent<Collider>(out collider))
					{
						portalAwareRendererTarget.SetCollider(collider);
					}
				}
			}
		}

		// Token: 0x06002BB1 RID: 11185 RVA: 0x00144E4C File Offset: 0x0014304C
		private void OnDrawGizmosSelected()
		{
			Bounds bounds = this.boundsOverride ?? RendererUtility.GetBounds<Renderer>(this.targetRenderers, true, this.targetRenderersToIgnore);
			Bounds bounds2 = this.boundsOverride ?? RendererUtility.GetBounds<Renderer>(this.targetRenderers, !this.useAdvancedSkinnedBoundsCheck, this.targetRenderersToIgnore);
			Gizmos.color = Color.yellow;
			Gizmos.DrawWireCube(bounds2.center, bounds2.size);
			Gizmos.color = Color.yellow * 0.5f;
			Gizmos.DrawWireCube(bounds.center, bounds.size);
			if (this.useAdvancedSkinnedBoundsCheck && this.smrBoundingBones != null)
			{
				Gizmos.color = Color.yellow;
				int count = this.smrBoundingBones.Count;
				for (int i = 0; i < count; i++)
				{
					BoxCollider collider = this.smrBoundingBones[i].Collider;
					if (collider.gameObject.activeInHierarchy)
					{
						Gizmos.matrix = collider.transform.localToWorldMatrix;
						Gizmos.DrawWireCube(collider.center, collider.size);
					}
				}
			}
		}

		// Token: 0x0400358A RID: 13706
		public const int MaxClipPlanes = 4;

		// Token: 0x0400358B RID: 13707
		private static readonly List<Material> reusableMaterials = new List<Material>();

		// Token: 0x0400358C RID: 13708
		private static readonly Dictionary<Transform, Transform> targetLookup = new Dictionary<Transform, Transform>();

		// Token: 0x0400358D RID: 13709
		private static readonly HashSet<PortalHandle> clipPlanePortalHandles = new HashSet<PortalHandle>();

		// Token: 0x0400358E RID: 13710
		private static readonly HashSet<long> parentPortalHashCodes = new HashSet<long>();

		// Token: 0x0400358F RID: 13711
		private static readonly Vector4[] targetClipPlanes = new Vector4[4];

		// Token: 0x04003590 RID: 13712
		private static readonly Vector3[] obbVertices = new Vector3[8];

		// Token: 0x04003591 RID: 13713
		private static readonly Vector3[] portalVertices = new Vector3[4];

		// Token: 0x04003592 RID: 13714
		private static readonly Vector3[] satAxes = new Vector3[6];

		// Token: 0x04003593 RID: 13715
		private static MaterialPropertyBlock _propertyBlock;

		// Token: 0x04003594 RID: 13716
		private NativePortalScene nativeScene;

		// Token: 0x04003595 RID: 13717
		private static Vector3 portalSortCenter;

		// Token: 0x04003596 RID: 13718
		private readonly List<PortalHandle> activeHandles = new List<PortalHandle>();

		// Token: 0x04003597 RID: 13719
		private readonly List<Transform> targetObjects = new List<Transform>();

		// Token: 0x04003598 RID: 13720
		private readonly List<Renderer> targetRenderers = new List<Renderer>();

		// Token: 0x04003599 RID: 13721
		private readonly List<PortalAwareRenderer.Clone> clones = new List<PortalAwareRenderer.Clone>();

		// Token: 0x0400359A RID: 13722
		private List<PortalAwareRenderer.SkinnedMeshBone> smrBoundingBones;

		// Token: 0x0400359B RID: 13723
		private HashSet<Renderer> targetRenderersToIgnore;

		// Token: 0x0400359C RID: 13724
		[SerializeField]
		private PortalAwareRenderer.ObjectType objectType = PortalAwareRenderer.ObjectType.Enemy;

		// Token: 0x0400359D RID: 13725
		[SerializeField]
		private bool useAdvancedSkinnedBoundsCheck;

		// Token: 0x0400359E RID: 13726
		private Transform cachedTransform;

		// Token: 0x0400359F RID: 13727
		private int activeCloneCount;

		// Token: 0x040035A0 RID: 13728
		private bool initializedTargets;

		// Token: 0x040035A1 RID: 13729
		private PortalAwareRenderer parent;

		// Token: 0x040035A2 RID: 13730
		private bool hasParent;

		// Token: 0x040035A3 RID: 13731
		private PortalHandle parentPortalHandle;

		// Token: 0x040035A4 RID: 13732
		private Bounds? boundsOverride;

		// Token: 0x040035A5 RID: 13733
		private int clipPlaneCount;

		// Token: 0x040035A6 RID: 13734
		private Func<PortalAwareRenderer, PortalHandle, bool> portalHandleFilter;

		// Token: 0x0200071A RID: 1818
		private enum ObjectType
		{
			// Token: 0x040035A8 RID: 13736
			Undefined,
			// Token: 0x040035A9 RID: 13737
			Enemy,
			// Token: 0x040035AA RID: 13738
			Player
		}

		// Token: 0x0200071B RID: 1819
		public sealed class Clone
		{
			// Token: 0x06002BB5 RID: 11189 RVA: 0x0014507D File Offset: 0x0014327D
			public bool TryGetPortalHandle(out PortalHandle result)
			{
				if (this.portalHandle == null)
				{
					result = default(PortalHandle);
					return false;
				}
				result = this.portalHandle.Value;
				return true;
			}

			// Token: 0x06002BB6 RID: 11190 RVA: 0x001450A7 File Offset: 0x001432A7
			public void SetPortalHandle(PortalHandle? handle)
			{
				this.portalHandle = handle;
			}

			// Token: 0x040035AB RID: 13739
			public readonly Dictionary<Transform, Transform> ObjectsLookup = new Dictionary<Transform, Transform>();

			// Token: 0x040035AC RID: 13740
			public PortalAwareRenderer PortalAwareRenderer;

			// Token: 0x040035AD RID: 13741
			public Transform Transform;

			// Token: 0x040035AE RID: 13742
			public GameObject GameObject;

			// Token: 0x040035AF RID: 13743
			private PortalHandle? portalHandle;
		}

		// Token: 0x0200071C RID: 1820
		public sealed class SkinnedMeshBone
		{
			// Token: 0x06002BB8 RID: 11192 RVA: 0x001450C3 File Offset: 0x001432C3
			public SkinnedMeshBone(BoxCollider collider, int childCount)
			{
				this.Collider = collider;
				this.BaseOffset = collider.transform.localPosition;
				this.hasLCPR = collider.TryGetComponent<LateCopyPositionAndRotation>(out this.lcpr);
				this.ChildCount = childCount;
			}

			// Token: 0x06002BB9 RID: 11193 RVA: 0x001450FC File Offset: 0x001432FC
			public bool TryGetLCPR(out LateCopyPositionAndRotation lcpr)
			{
				lcpr = this.lcpr;
				return this.hasLCPR && lcpr != null;
			}

			// Token: 0x040035B0 RID: 13744
			public readonly BoxCollider Collider;

			// Token: 0x040035B1 RID: 13745
			public readonly Vector3 BaseOffset;

			// Token: 0x040035B2 RID: 13746
			public readonly bool HasCopyPosRot;

			// Token: 0x040035B3 RID: 13747
			public readonly int ChildCount;

			// Token: 0x040035B4 RID: 13748
			private readonly bool hasLCPR;

			// Token: 0x040035B5 RID: 13749
			private readonly LateCopyPositionAndRotation lcpr;
		}
	}
}
