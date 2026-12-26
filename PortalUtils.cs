using System;
using System.Linq;
using ULTRAKILL.Portal.Geometry;
using ULTRAKILL.Portal.Native;
using UnityEngine;

namespace ULTRAKILL.Portal
{
	// Token: 0x0200070A RID: 1802
	public static class PortalUtils
	{
		// Token: 0x06002B3B RID: 11067 RVA: 0x00140F3B File Offset: 0x0013F13B
		public static void AddForceAtPositionPortalAware(PhysicsCastResult hit, Vector3 force, Vector3 position, ForceMode mode = ForceMode.Force)
		{
			if (hit.rigidbody != null)
			{
				hit.rigidbody.AddForceAtPosition(force, position, mode);
				return;
			}
			PortalUtils.AddForceAtPositionPortalAware(hit.transform.gameObject, force, position, mode);
		}

		// Token: 0x06002B3C RID: 11068 RVA: 0x00140F6D File Offset: 0x0013F16D
		public static void AddForceAtPositionPortalAware(RaycastHit hit, Vector3 force, Vector3 position, ForceMode mode = ForceMode.Force)
		{
			if (hit.rigidbody != null)
			{
				hit.rigidbody.AddForceAtPosition(force, position, mode);
				return;
			}
			PortalUtils.AddForceAtPositionPortalAware(hit.transform.gameObject, force, position, mode);
		}

		// Token: 0x06002B3D RID: 11069 RVA: 0x00140FA4 File Offset: 0x0013F1A4
		public static void AddForceAtPositionPortalAware(GameObject obj, Vector3 force, Vector3 position, ForceMode mode = ForceMode.Force)
		{
			if (obj == null)
			{
				return;
			}
			PortalAwareRendererClone portalAwareRendererClone;
			if (obj.TryGetComponent<PortalAwareRendererClone>(out portalAwareRendererClone))
			{
				PortalHandle portalHandle;
				if (portalAwareRendererClone.TargetTransform == null || !portalAwareRendererClone.Owner.TryGetPortalHandle(out portalHandle))
				{
					return;
				}
				obj = portalAwareRendererClone.TargetTransform.gameObject;
				Matrix4x4 travelMatrix = MonoSingleton<PortalManagerV2>.Instance.Scene.GetPortalObject(portalHandle).GetTravelMatrix((portalHandle.side == PortalSide.Enter) ? PortalSide.Exit : PortalSide.Enter);
				force = travelMatrix.MultiplyVector(force).normalized * force.magnitude;
				position = travelMatrix.MultiplyPoint3x4(position);
			}
			Rigidbody rigidbody;
			if (obj.TryGetComponent<Rigidbody>(out rigidbody))
			{
				rigidbody.AddForceAtPosition(force, position, mode);
			}
		}

		// Token: 0x06002B3E RID: 11070 RVA: 0x0014104F File Offset: 0x0013F24F
		public static void AddForcePortalAware(PhysicsCastResult hit, Vector3 force, ForceMode mode = ForceMode.Force)
		{
			if (hit.rigidbody != null)
			{
				hit.rigidbody.AddForce(force, mode);
				return;
			}
			PortalUtils.AddForcePortalAware(hit.transform.gameObject, force, mode, false);
		}

		// Token: 0x06002B3F RID: 11071 RVA: 0x00141080 File Offset: 0x0013F280
		public static void AddForcePortalAware(RaycastHit hit, Vector3 force, ForceMode mode = ForceMode.Force)
		{
			if (hit.rigidbody != null)
			{
				hit.rigidbody.AddForce(force, mode);
				return;
			}
			PortalUtils.AddForcePortalAware(hit.transform.gameObject, force, mode, false);
		}

		// Token: 0x06002B40 RID: 11072 RVA: 0x001410B4 File Offset: 0x0013F2B4
		public static void AddForcePortalAware(GameObject obj, Vector3 force, ForceMode mode = ForceMode.Force, bool searchParent = false)
		{
			if (obj == null)
			{
				return;
			}
			PortalAwareRendererClone portalAwareRendererClone;
			if (searchParent)
			{
				PortalAwareRendererClone componentInParent = obj.GetComponentInParent<PortalAwareRendererClone>();
				if (componentInParent != null)
				{
					PortalHandle portalHandle;
					if (componentInParent.TargetTransform == null || !componentInParent.Owner.TryGetPortalHandle(out portalHandle))
					{
						return;
					}
					obj = componentInParent.TargetTransform.gameObject;
					force = MonoSingleton<PortalManagerV2>.Instance.Scene.GetPortalObject(portalHandle).GetTravelMatrix((portalHandle.side == PortalSide.Enter) ? PortalSide.Exit : PortalSide.Enter).MultiplyVector(force).normalized * force.magnitude;
				}
			}
			else if (obj.TryGetComponent<PortalAwareRendererClone>(out portalAwareRendererClone))
			{
				if (portalAwareRendererClone.TargetTransform == null)
				{
					return;
				}
				obj = portalAwareRendererClone.TargetTransform.gameObject;
			}
			Rigidbody rigidbody;
			if (searchParent)
			{
				Rigidbody componentInParent2 = obj.GetComponentInParent<Rigidbody>();
				if (componentInParent2 != null)
				{
					componentInParent2.AddForce(force, mode);
					return;
				}
			}
			else if (obj.TryGetComponent<Rigidbody>(out rigidbody))
			{
				rigidbody.AddForce(force, mode);
			}
		}

		// Token: 0x06002B41 RID: 11073 RVA: 0x001411AC File Offset: 0x0013F3AC
		public static Portal GetPortalObject(PortalHandle handle)
		{
			return MonoSingleton<PortalManagerV2>.Instance.Scene.GetPortalObject(handle);
		}

		// Token: 0x06002B42 RID: 11074 RVA: 0x001411C0 File Offset: 0x0013F3C0
		public static NativePortalTransform GetTransform(PortalHandle handle, bool reverseSide)
		{
			PortalSide side = reverseSide ? handle.side.Reverse() : handle.side;
			return PortalUtils.GetPortalObject(handle).GetTransform(side);
		}

		// Token: 0x06002B43 RID: 11075 RVA: 0x001411F0 File Offset: 0x0013F3F0
		public static Matrix4x4 GetTravelMatrix(PortalHandle handle)
		{
			return MonoSingleton<PortalManagerV2>.Instance.Scene.GetTravelMatrix(handle);
		}

		// Token: 0x06002B44 RID: 11076 RVA: 0x00141202 File Offset: 0x0013F402
		public static Matrix4x4 GetTravelMatrix(PortalHandleSequence handles)
		{
			return MonoSingleton<PortalManagerV2>.Instance.Scene.GetTravelMatrix(handles);
		}

		// Token: 0x06002B45 RID: 11077 RVA: 0x00141215 File Offset: 0x0013F415
		public static Matrix4x4 GetTravelMatrix(PortalTraversalV2[] traversals)
		{
			return MonoSingleton<PortalManagerV2>.Instance.Scene.GetTravelMatrix(traversals);
		}

		// Token: 0x06002B46 RID: 11078 RVA: 0x00141228 File Offset: 0x0013F428
		public static PortalIdentifier GetPortalIdentifier(this PortalHandle handle)
		{
			PortalIdentifier result;
			if (MonoSingleton<PortalManagerV2>.Instance.Scene.portalIdentifiersLookup.TryGetValue(handle, out result))
			{
				return result;
			}
			return null;
		}

		// Token: 0x06002B47 RID: 11079 RVA: 0x00141254 File Offset: 0x0013F454
		public static PortalIdentifier GetPortalIdentifier(this PortalScene scene, PortalHandle handle)
		{
			PortalIdentifier result;
			if (scene.portalIdentifiersLookup.TryGetValue(handle, out result))
			{
				return result;
			}
			return null;
		}

		// Token: 0x06002B48 RID: 11080 RVA: 0x00141274 File Offset: 0x0013F474
		public static bool IsPointInFront(this PortalTransform transform, Vector3 point)
		{
			return Vector3.Dot(transform.back, point - transform.center) > 0f;
		}

		// Token: 0x06002B49 RID: 11081 RVA: 0x00141294 File Offset: 0x0013F494
		public static bool IsPointInFront(this NativePortalTransform transform, Vector3 point)
		{
			return Vector3.Dot(transform.back, point - transform.centerManaged) > 0f;
		}

		// Token: 0x06002B4A RID: 11082 RVA: 0x001412BB File Offset: 0x0013F4BB
		public static bool IsInFrontOfPortal(this Vector3 point, PortalTransform transform)
		{
			return transform.IsPointInFront(point);
		}

		// Token: 0x06002B4B RID: 11083 RVA: 0x001412C4 File Offset: 0x0013F4C4
		public static bool IsInFrontOfPortal(this Vector3 point, NativePortalTransform transform)
		{
			return transform.IsPointInFront(point);
		}

		// Token: 0x06002B4C RID: 11084 RVA: 0x001412D0 File Offset: 0x0013F4D0
		public static bool IsCompletelyInFrontOf(this PortalTransform portal, Collider col)
		{
			SphereCollider sphereCollider = col as SphereCollider;
			if (sphereCollider != null)
			{
				return portal.IsCompletelyInFrontOfSphere(sphereCollider);
			}
			MeshCollider meshCollider = col as MeshCollider;
			if (meshCollider != null)
			{
				Vector3[] vertices = meshCollider.sharedMesh.vertices;
				return !portal.IsAnyPointInFront(vertices);
			}
			Vector3[] points = PortalUtils.BoundsToWorldPoints(col.bounds);
			return !portal.IsAnyPointInFront(points);
		}

		// Token: 0x06002B4D RID: 11085 RVA: 0x00141328 File Offset: 0x0013F528
		public static bool IsCompletelyInFrontOf(this NativePortalTransform portal, Collider col)
		{
			SphereCollider sphereCollider = col as SphereCollider;
			if (sphereCollider != null)
			{
				return portal.IsCompletelyInFrontOfSphere(sphereCollider);
			}
			MeshCollider meshCollider = col as MeshCollider;
			if (meshCollider != null)
			{
				Vector3[] vertices = meshCollider.sharedMesh.vertices;
				return !portal.IsAnyPointInFront(vertices);
			}
			Vector3[] points = PortalUtils.BoundsToWorldPoints(col.bounds);
			return !portal.IsAnyPointInFront(points);
		}

		// Token: 0x06002B4E RID: 11086 RVA: 0x0014137E File Offset: 0x0013F57E
		public static bool IsPartiallyInFrontOf(this Collider col, PortalTransform portal)
		{
			return !portal.IsCompletelyInFrontOf(col);
		}

		// Token: 0x06002B4F RID: 11087 RVA: 0x0014138A File Offset: 0x0013F58A
		public static bool IsPartiallyInFrontOf(this Collider col, NativePortalTransform portal)
		{
			return !portal.IsCompletelyInFrontOf(col);
		}

		// Token: 0x06002B50 RID: 11088 RVA: 0x00141398 File Offset: 0x0013F598
		public static bool IsCompletelyInFrontOfSphere(this PortalTransform portal, SphereCollider col)
		{
			Vector3 position = col.transform.position;
			return !portal.IsPointInFront(position) && Mathf.Abs(portal.toLocal.MultiplyPoint3x4(position).z) >= col.radius;
		}

		// Token: 0x06002B51 RID: 11089 RVA: 0x001413E0 File Offset: 0x0013F5E0
		public static bool IsCompletelyInFrontOfSphere(this NativePortalTransform portal, SphereCollider col)
		{
			Vector3 position = col.transform.position;
			return !portal.IsPointInFront(position) && Mathf.Abs(portal.toLocalManaged.MultiplyPoint3x4(position).z) >= col.radius;
		}

		// Token: 0x06002B52 RID: 11090 RVA: 0x00141429 File Offset: 0x0013F629
		public static bool IsPartiallyInFrontOfSphere(this SphereCollider col, PortalTransform portal)
		{
			return !portal.IsCompletelyInFrontOfSphere(col);
		}

		// Token: 0x06002B53 RID: 11091 RVA: 0x00141438 File Offset: 0x0013F638
		private static bool IsAnyPointInFront(this PortalTransform portal, Vector3[] points)
		{
			return points.Any((Vector3 vert) => vert.IsInFrontOfPortal(portal));
		}

		// Token: 0x06002B54 RID: 11092 RVA: 0x00141464 File Offset: 0x0013F664
		private static bool IsAnyPointInFront(this NativePortalTransform portal, Vector3[] points)
		{
			return points.Any((Vector3 vert) => vert.IsInFrontOfPortal(portal));
		}

		// Token: 0x06002B55 RID: 11093 RVA: 0x00141490 File Offset: 0x0013F690
		private static Vector3[] BoundsToWorldPoints(Bounds bounds)
		{
			return new Vector3[]
			{
				bounds.min,
				new Vector3(bounds.min.x, bounds.min.y, bounds.max.z),
				new Vector3(bounds.min.x, bounds.max.y, bounds.min.z),
				new Vector3(bounds.min.x, bounds.max.y, bounds.max.z),
				new Vector3(bounds.max.x, bounds.min.y, bounds.min.z),
				new Vector3(bounds.max.x, bounds.min.y, bounds.max.z),
				new Vector3(bounds.max.x, bounds.max.y, bounds.min.z),
				bounds.max
			};
		}

		// Token: 0x06002B56 RID: 11094 RVA: 0x001415E0 File Offset: 0x0013F7E0
		public static bool FindClosestLinkPositions(this PortalIdentifier portalId, Vector3 point, out Vector3 entryPos, out Vector3 exitPos)
		{
			PortalUtils.<>c__DisplayClass27_0 CS$<>8__locals1 = new PortalUtils.<>c__DisplayClass27_0();
			CS$<>8__locals1.point = point;
			portalId.GetValidLinks();
			if (portalId.IsValidLinkExist)
			{
				float min = portalId.GetValidLinks().Min(new Func<PortalNavMeshLink, float>(CS$<>8__locals1.<FindClosestLinkPositions>g__distance|0));
				PortalNavMeshLink portalNavMeshLink = portalId.GetValidLinks().First((PortalNavMeshLink link) => CS$<>8__locals1.<FindClosestLinkPositions>g__distance|0(link) == min);
				entryPos = portalNavMeshLink.data.startPosition;
				exitPos = portalNavMeshLink.data.endPosition;
				return true;
			}
			entryPos = default(Vector3);
			exitPos = default(Vector3);
			return false;
		}

		// Token: 0x06002B57 RID: 11095 RVA: 0x0014168C File Offset: 0x0013F88C
		public static void GenerateLineRendererSegments(this MonoBehaviour caller, LineRenderer lr, PortalTraversalV2[] portalTraversals)
		{
			LineRendererPortalHelper.GetOrCreateHelper(lr).UpdateTraversals(portalTraversals);
			foreach (CopyLineRenderer copyLineRenderer in caller.GetComponentsInChildren<CopyLineRenderer>())
			{
				if (!(copyLineRenderer.toCopy != lr))
				{
					LineRendererPortalHelper.GetOrCreateHelper(copyLineRenderer.lr).UpdateTraversals(portalTraversals);
				}
			}
		}
	}
}
