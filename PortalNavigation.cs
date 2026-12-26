using System;
using System.Buffers;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using PrivateAPIBridge;
using ULTRAKILL.Portal.Geometry;
using ULTRAKILL.Portal.Native;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.AI;

namespace ULTRAKILL.Portal
{
	// Token: 0x020006DD RID: 1757
	public class PortalNavigation
	{
		// Token: 0x06002A66 RID: 10854 RVA: 0x0013A764 File Offset: 0x00138964
		public unsafe bool TryGetNavPoint(PortalHandle handle, out Vector3 point)
		{
			Portal portalObject = MonoSingleton<PortalManagerV2>.Instance.Scene.GetPortalObject(handle);
			NativePortalTransform transform = portalObject.GetTransform(handle.side);
			PlaneShape shape = portalObject.GetShape();
			Vector3 normalized = Vector3.ProjectOnPlane(-transform.forward, Vector3.up).normalized;
			float boundingRadius = shape.GetBoundingRadius();
			point = transform.centerManaged + normalized * 1f;
			NavMeshHit navMeshHit;
			if (!NavMesh.SamplePosition(point, out navMeshHit, boundingRadius * 1.5f, -1))
			{
				return false;
			}
			Vector3 position = navMeshHit.position;
			float width = shape.width;
			float height = shape.height;
			float3 center = transform.center;
			float3 right = transform.right;
			float3 up = transform.up;
			float3 @float;
			PlaneShapeExtensions.GetClosestPoint(width, height, center, right, up, Unsafe.As<Vector3, float3>(ref position), Unsafe.As<Vector3, float3>(ref point), out @float);
			if (Vector3.SqrMagnitude(position - *Unsafe.As<float3, Vector3>(ref @float)) > 49f)
			{
				return false;
			}
			point = navMeshHit.position;
			return true;
		}

		// Token: 0x06002A67 RID: 10855 RVA: 0x0013A870 File Offset: 0x00138A70
		public unsafe void GenerateLinks(PortalScene scene, PortalIdentifier identifier)
		{
			identifier.ResetDirtiness();
			PortalHandle handle = identifier.Handle;
			Portal portalObject = scene.GetPortalObject(handle);
			if (!portalObject.GetTravelFlags(handle.side).HasFlag(PortalTravellerFlags.Enemy))
			{
				return;
			}
			NativePortalTransform transform = portalObject.GetTransform(handle.side);
			NativePortalTransform transform2 = portalObject.GetTransform(handle.side.Reverse());
			if (Vector3.Dot(transform.up, transform2.up) < -0.1f)
			{
				return;
			}
			PlaneShape shape = portalObject.GetShape();
			float num = shape.width / 2f;
			float d = shape.height / 2f;
			int num2 = Mathf.CeilToInt(num);
			int num3 = Mathf.CeilToInt(shape.height / 4f);
			int num4 = (num3 + 1) * (num2 + 1);
			int num5 = Mathf.Max(1, NavMesh.GetSettingsCount());
			int num6 = (num2 + 1) * (num3 + 1) * num5;
			NavMeshLinkData[] array = new NavMeshLinkData[num6];
			NavMeshLinkInstance[] array2 = new NavMeshLinkInstance[num6];
			Vector3[] array3 = new Vector3[num6];
			float d2 = portalObject.LinkOffset(handle.side);
			float d3 = portalObject.LinkOffset(handle.side.Reverse());
			bool flag = transform.IsFloor();
			bool flag2 = transform2.IsFloor();
			Vector3 vector = (!flag) ? new Vector3(transform.back.x, 0f, transform.back.z).normalized : transform.backManaged;
			vector *= d2;
			Vector3 vector2 = (!flag2) ? new Vector3(transform2.back.x, 0f, transform2.back.z).normalized : transform2.backManaged;
			vector2 *= d3;
			Vector3 a = transform.centerManaged + transform.leftManaged * num + transform.upManaged * d;
			Vector3 a2 = transform2.centerManaged + transform2.rightManaged * num + transform2.upManaged * d;
			float num7 = 0.5f;
			float num8 = 1f / (float)num2;
			float num9 = 1f / (float)num3;
			Vector3 zero = Vector3.zero;
			Quaternion identity = Quaternion.identity;
			bool flag3 = transform.left.y != 0f || transform2.left.y != 0f;
			int settingsCount = NavMesh.GetSettingsCount();
			new Span<int>(stackalloc byte[(UIntPtr)2048], 512);
			int[] array4 = null;
			Span<int> span;
			if (settingsCount >= 64)
			{
				span = new Span<int>(stackalloc byte[(UIntPtr)256], 64);
			}
			else
			{
				span = (array4 = ArrayPool<int>.Shared.Rent(64));
			}
			Span<int> span2 = span;
			span2 = span2.Slice(0, settingsCount);
			for (int i = 0; i < span2.Length; i++)
			{
				NavMeshBuildSettings navMeshBuildSettings;
				NavMeshExtensions.GetSettingsByIndex_Injected(i, out navMeshBuildSettings);
				*span2[i] = navMeshBuildSettings.agentTypeID;
			}
			Span<NavMeshLinkData> span3 = array.AsSpan<NavMeshLinkData>();
			Span<Vector3> span4 = array3.AsSpan<Vector3>();
			Span<NavMeshLinkInstance> span5 = array2.AsSpan<NavMeshLinkInstance>();
			for (int j = 0; j <= num2; j++)
			{
				float num10 = shape.width * ((float)j * num8);
				if (!flag3)
				{
					if (j == 0)
					{
						num10 += num7;
					}
					else if (j == num2)
					{
						num10 -= num7;
					}
				}
				Vector3 a3 = a + transform.rightManaged * num10;
				Vector3 a4 = a2 + transform2.leftManaged * num10;
				for (int k = 0; k <= num3; k++)
				{
					float d4 = shape.height * ((float)k * num9);
					Vector3 vector3 = a3 + transform.downManaged * d4;
					Vector3 a5 = a4 + transform2.downManaged * d4;
					Vector3 vector4 = vector;
					if (flag)
					{
						vector4 += (vector3 - transform.centerManaged).normalized * 0.5f;
					}
					Vector3 sourcePosition = vector3 + vector4;
					Vector3 vector5 = vector2;
					if (flag2)
					{
						vector5 += (a5 - transform2.centerManaged).normalized * 0.5f;
					}
					Vector3 sourcePosition2 = a5 + vector5;
					float num11 = Mathf.Min(shape.width * num8, shape.height * num9) / 2f;
					num11 += portalObject.additionalSampleThreshold;
					NavMeshHit navMeshHit;
					bool flag4 = NavMesh.SamplePosition(sourcePosition, out navMeshHit, num11, -1);
					NavMeshHit navMeshHit2;
					bool flag5 = NavMesh.SamplePosition(sourcePosition2, out navMeshHit2, num11, -1);
					bool flag6 = !flag4 || !flag5;
					NavMeshLinkData navMeshLinkData = new NavMeshLinkData
					{
						startPosition = navMeshHit.position,
						endPosition = navMeshHit2.position,
						costModifier = 0f,
						bidirectional = false
					};
					for (int l = 0; l < span2.Length; l++)
					{
						int index = l * num4 + (j * (num3 + 1) + k);
						int agentTypeID = *span2[l];
						ref NavMeshLinkData ptr = ref span3[index];
						navMeshLinkData.agentTypeID = agentTypeID;
						ptr = navMeshLinkData;
						ref NavMeshLinkInstance ptr2 = ref span5[index];
						if (!flag6)
						{
							int id = NavMeshExtensions.AddLinkInternal_Injected(ref ptr, ref zero, ref identity);
							ref ptr2.SetID(id);
							ptr2.owner = identifier;
						}
						*span4[index] = vector3;
					}
				}
			}
			if (array4 != null)
			{
				ArrayPool<int>.Shared.Return(array4, false);
			}
			identifier.SetLinks(array, array2, array3);
		}

		// Token: 0x06002A68 RID: 10856 RVA: 0x0013AE08 File Offset: 0x00139008
		public void Sync(PortalScene scene)
		{
			List<PortalIdentifier> identifiers = scene.identifiers;
			int count = identifiers.Count;
			for (int i = 0; i < count; i++)
			{
				PortalIdentifier portalIdentifier = identifiers[i];
				PortalHandle handle = portalIdentifier.Handle;
				if (portalIdentifier.UpdateDirtiness() && portalIdentifier.CheckUpdateDiff())
				{
					portalIdentifier.QueueLinksForRemoval();
					this.GenerateLinks(scene, portalIdentifier);
				}
			}
		}

		// Token: 0x06002A69 RID: 10857 RVA: 0x0013AE5C File Offset: 0x0013905C
		public void RemoveQueuedLinks(PortalScene scene)
		{
			this.linkRemovalTimer += Time.deltaTime;
			if (this.linkRemovalTimer < 0.3f)
			{
				return;
			}
			this.linkRemovalTimer = 0f;
			List<PortalIdentifier> identifiers = scene.identifiers;
			int count = identifiers.Count;
			for (int i = 0; i < count; i++)
			{
				identifiers[i].RemoveQueuedLinks();
			}
		}

		// Token: 0x0400346E RID: 13422
		private NativeList<BoxcastCommand> boxcastCommands;

		// Token: 0x0400346F RID: 13423
		private const int STACK_THRESHOLD = 64;

		// Token: 0x04003470 RID: 13424
		private float linkRemovalTimer;
	}
}
