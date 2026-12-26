using System;
using ULTRAKILL.Enemy;
using ULTRAKILL.Portal.Geometry;
using ULTRAKILL.Portal.Native;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.AI;

namespace ULTRAKILL.Portal
{
	// Token: 0x0200070F RID: 1807
	public static class PortalEnemyUtils
	{
		// Token: 0x06002B60 RID: 11104 RVA: 0x00141738 File Offset: 0x0013F938
		public static bool GetPortalVisionPos(this NavMeshAgent nma, AcquirePortalVisionState state, Vector3 currentPos, out Vector3 closestPos)
		{
			AcquirePortalVisionType type = state.type;
			if (type == AcquirePortalVisionType.PROJECT_W_NORMAL)
			{
				return PortalEnemyUtils.CalcNavPosToPortalProjection_TargetWithPortalNormal(currentPos, state.target, nma.areaMask, out closestPos);
			}
			if (type != AcquirePortalVisionType.PROJECT_W_CENTER)
			{
				closestPos = default(Vector3);
				return false;
			}
			return PortalEnemyUtils.CalcNavPosToPortalProjection_TargetToPortalCenter(currentPos, state.target, nma.areaMask, out closestPos);
		}

		// Token: 0x06002B61 RID: 11105 RVA: 0x00141788 File Offset: 0x0013F988
		public static bool CalcNavPosToPortalProjection_TargetWithPortalNormal(Vector3 currentPos, TargetData target, int areaMask, out Vector3 navPos)
		{
			if (target.handle.portals.Count == 0)
			{
				navPos = default(Vector3);
				return false;
			}
			PortalHandleSequence portalHandleSequence;
			PortalHandle portalHandle = target.handle.portals[portalHandleSequence.Count - 1].Reverse();
			Vector3 normalized = PortalUtils.GetPortalObject(portalHandle).GetTransform(portalHandle.side).backManaged.normalized;
			return PortalEnemyUtils.FindClosestNavMeshPoint(normalized * Vector3.Dot(normalized, currentPos - target.position) + target.position, areaMask, out navPos);
		}

		// Token: 0x06002B62 RID: 11106 RVA: 0x00141820 File Offset: 0x0013FA20
		public static bool CalcNavPosToPortalProjection_TargetToPortalCenter(Vector3 currentPos, TargetData target, int areaMask, out Vector3 navPos)
		{
			if (target.handle.portals.Count == 0)
			{
				navPos = default(Vector3);
				return false;
			}
			PortalHandleSequence portalHandleSequence;
			PortalHandle portalHandle = target.handle.portals[portalHandleSequence.Count - 1].Reverse();
			NativePortalTransform transform = PortalUtils.GetPortalObject(portalHandle).GetTransform(portalHandle.side);
			Vector3 normalized = (transform.centerManaged - target.position).normalized;
			return PortalEnemyUtils.FindClosestNavMeshPoint(normalized * Vector3.Dot(normalized, currentPos - transform.centerManaged) + transform.centerManaged, areaMask, out navPos);
		}

		// Token: 0x06002B63 RID: 11107 RVA: 0x001418C4 File Offset: 0x0013FAC4
		private static bool FindClosestNavMeshPoint(Vector3 point, int areaMask, out Vector3 navMeshPos)
		{
			RaycastHit raycastHit;
			if (Physics.Raycast(point, Vector3.down, out raycastHit, 20f, LayerMaskDefaults.Get(LMD.Environment), QueryTriggerInteraction.Ignore))
			{
				navMeshPos = raycastHit.point;
				return true;
			}
			NavMeshHit navMeshHit;
			if (NavMesh.SamplePosition(point, out navMeshHit, 10f, areaMask))
			{
				navMeshPos = navMeshHit.position;
				return true;
			}
			navMeshPos = point;
			return false;
		}

		// Token: 0x06002B64 RID: 11108 RVA: 0x00141928 File Offset: 0x0013FB28
		public static bool IsTargetInPortalOrth(this TargetData target)
		{
			if (target.handle.portals.Count == 0)
			{
				return false;
			}
			PortalHandleSequence portalHandleSequence;
			PortalHandle portalHandle = target.handle.portals[portalHandleSequence.Count - 1].Reverse();
			Portal portalObject = PortalUtils.GetPortalObject(portalHandle);
			NativePortalTransform transform = portalObject.GetTransform(portalHandle.side);
			Vector3 b = 2f * Vector3.Distance(target.position, transform.centerManaged) * transform.backManaged;
			Vector3 position = target.position;
			Vector3 v = position + b;
			IPortalShape shape = portalObject.shape;
			float3 @float = v;
			Vector3 a = transform.WorldToLocal(@float);
			float3 float2 = position;
			Vector3 vector;
			return shape.DidCross(a, transform.WorldToLocal(float2), out vector);
		}

		// Token: 0x06002B65 RID: 11109 RVA: 0x001419E8 File Offset: 0x0013FBE8
		public static bool IsRayObstructedByHitOrPortal(Vector3 origin, Vector3 direction, float distance, int collissionMask, out Vector3 endPos, out Vector3 endDirection, out PortalTraversalV2[] portalTraversals, QueryTriggerInteraction queryTriggerInteraction = QueryTriggerInteraction.UseGlobal)
		{
			PhysicsCastResult physicsCastResult;
			Vector3 vector;
			bool flag = PortalPhysicsV2.Raycast(origin, direction, distance, collissionMask, out physicsCastResult, out portalTraversals, out vector, queryTriggerInteraction);
			if (portalTraversals.Length != 0)
			{
				PortalTraversalV2 portalTraversalV = portalTraversals[0];
				endPos = portalTraversalV.entrancePoint;
				endDirection = portalTraversalV.entranceDirection;
				return true;
			}
			endDirection = direction;
			if (flag)
			{
				endPos = physicsCastResult.point;
				return true;
			}
			endPos = vector;
			return false;
		}
	}
}
