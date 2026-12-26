using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using ULTRAKILL.Portal.Native;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Mathematics;
using UnityEngine;

namespace ULTRAKILL.Portal
{
	// Token: 0x020006FF RID: 1791
	[BurstCompile]
	public class PortalScene : IDisposable
	{
		// Token: 0x06002AF7 RID: 10999 RVA: 0x0013FD2E File Offset: 0x0013DF2E
		[BurstCompile]
		public static void CalculateMatrices(int depth, in NativeArray<NativePortal> singleMatrices, ref NativeArray<float4x4> matrices)
		{
			PortalScene.CalculateMatrices_00002A31$BurstDirectCall.Invoke(depth, singleMatrices, ref matrices);
		}

		// Token: 0x06002AF8 RID: 11000 RVA: 0x0013FD38 File Offset: 0x0013DF38
		private unsafe void UpdatePortalSequences(int depth, int lastNumAddedSquences, NativeList<NativePortal> portals)
		{
			Span<bool> span = this.visionPossible.AsArray().AsSpan();
			Span<NativePortal> span2 = portals.AsArray().AsSpan();
			int length = span2.Length;
			int num;
			if (depth == 0)
			{
				this.portalSequences.Clear();
				this.culledSequences.Clear();
				this.portalSequences.Add(default(PortalHandleSequence));
				this.culledSequences.Add(false);
				num = 1;
			}
			else if (depth == 1)
			{
				for (int i = 0; i < length; i++)
				{
					PortalHandle handle = span2[i].handle;
					this.portalSequences.Add(new PortalHandleSequence(new PortalHandle[]
					{
						handle
					}));
					this.culledSequences.Add(false);
				}
				num = 1;
			}
			else
			{
				num = this.portalSequences.Count;
				Span<PortalHandleSequence> span3 = CollectionsMarshal.AsSpan<PortalHandleSequence>(this.portalSequences);
				for (int j = lastNumAddedSquences; j < num; j++)
				{
					PortalHandleSequence portalHandleSequence = *span3[j];
					ref PortalHandle ptr = portalHandleSequence[portalHandleSequence.Count - 1];
					int num2 = (j - lastNumAddedSquences) % length;
					int num3 = (ptr.side == PortalSide.Enter) ? (num2 + 1) : (num2 - 1);
					PortalHandleSequence item = portalHandleSequence.Append(PortalHandle.None);
					for (int k = 0; k < length; k++)
					{
						PortalHandle handle2 = span2[k].handle;
						bool flag = *span[num3 * length + k];
						this.culledSequences.Add(num3 == k || flag);
						item[item.Count - 1] = handle2;
						this.portalSequences.Add(item);
					}
				}
			}
			if (depth < 2)
			{
				this.UpdatePortalSequences(depth + 1, num, portals);
			}
		}

		// Token: 0x06002AF9 RID: 11001 RVA: 0x0013FEF4 File Offset: 0x0013E0F4
		public PortalScene()
		{
			this.sequenceHandleCache = new NativeList<PortalHandle>(0, Allocator.Persistent);
			this.raySegmentCache = new NativeList<PortalScene.PortalRaySegment>(0, Allocator.Persistent);
			this.visionPossible = new NativeList<bool>(0, Allocator.Persistent);
		}

		// Token: 0x06002AFA RID: 11002 RVA: 0x0013FF6C File Offset: 0x0013E16C
		public bool IsTraversable(Portal portal, PortalSide side, bool asEnemy = false)
		{
			PortalTravellerFlags travelFlags = portal.GetTravelFlags(side);
			return travelFlags.HasFlag(asEnemy ? PortalTravellerFlags.Enemy : PortalTravellerFlags.Player);
		}

		// Token: 0x06002AFB RID: 11003 RVA: 0x0013FF98 File Offset: 0x0013E198
		public float GetMinimumPassThroughSpeed(Portal portal, PortalSide side)
		{
			if (!portal)
			{
				return 0f;
			}
			if (side != PortalSide.Enter)
			{
				return portal.minimumExitSideSpeed;
			}
			return portal.minimumEntrySideSpeed;
		}

		// Token: 0x06002AFC RID: 11004 RVA: 0x0013FFB9 File Offset: 0x0013E1B9
		[BurstCompile]
		private static void Internal_FindCrossedPortals(in NativePortalScene lastScene, in NativePortalScene currentScene, in float3 a, in float3 b, ref NativeList<NativePortalIntersection> intersections)
		{
			PortalScene.Internal_FindCrossedPortals_00002A36$BurstDirectCall.Invoke(lastScene, currentScene, a, b, ref intersections);
		}

		// Token: 0x06002AFD RID: 11005 RVA: 0x0013FFC8 File Offset: 0x0013E1C8
		public bool FindCrossedPortals(Vector3 lastPos, Vector3 pos, out List<ValueTuple<PortalHandle, Vector3, float>> hitPortals)
		{
			hitPortals = new List<ValueTuple<PortalHandle, Vector3, float>>();
			this.intersections.Clear();
			float3 @float = lastPos;
			float3 float2 = pos;
			PortalScene.Internal_FindCrossedPortals(this.lastScene, this.nativeScene, @float, float2, ref this.intersections);
			foreach (NativePortalIntersection nativePortalIntersection in this.intersections)
			{
				hitPortals.Add(new ValueTuple<PortalHandle, Vector3, float>(nativePortalIntersection.handle, nativePortalIntersection.point, nativePortalIntersection.distance));
			}
			hitPortals.Sort((ValueTuple<PortalHandle, Vector3, float> a, ValueTuple<PortalHandle, Vector3, float> b) => a.Item3.CompareTo(b.Item3));
			return hitPortals.Count > 0;
		}

		// Token: 0x06002AFE RID: 11006 RVA: 0x001400A4 File Offset: 0x0013E2A4
		public bool FindCrossedPortal(Vector3 lastPos, Vector3 pos, out PortalHandle handle, out Vector3 intersection)
		{
			handle = PortalHandle.None;
			intersection = Vector3.zero;
			List<ValueTuple<PortalHandle, Vector3, float>> list;
			if (!this.FindCrossedPortals(lastPos, pos, out list))
			{
				return false;
			}
			ValueTuple<PortalHandle, Vector3, float> valueTuple = list[0];
			PortalHandle item = valueTuple.Item1;
			Vector3 item2 = valueTuple.Item2;
			handle = item;
			intersection = item2;
			return true;
		}

		// Token: 0x06002AFF RID: 11007 RVA: 0x001400FA File Offset: 0x0013E2FA
		[BurstCompile]
		private static void Internal_FindPortalsBetween(in NativePortalScene currentScene, in float3 start, in float3 end, ref NativeList<NativePortalIntersection> intersections, bool allowBackfaces = false)
		{
			PortalScene.Internal_FindPortalsBetween_00002A39$BurstDirectCall.Invoke(currentScene, start, end, ref intersections, allowBackfaces);
		}

		// Token: 0x06002B00 RID: 11008 RVA: 0x00140107 File Offset: 0x0013E307
		[BurstCompile]
		private static void Internal_TraversePortalSequence(in NativePortalScene currentScene, in float3 start, in float3 end, in float3 realEnd, ref NativeList<PortalScene.PortalRaySegment> segments, in NativeList<PortalHandle> handles, out bool result)
		{
			PortalScene.Internal_TraversePortalSequence_00002A3A$BurstDirectCall.Invoke(currentScene, start, end, realEnd, ref segments, handles, out result);
		}

		// Token: 0x06002B01 RID: 11009 RVA: 0x00140118 File Offset: 0x0013E318
		public unsafe bool TraversePortalSequence(Vector3 start, Vector3 end, Vector3 realEnd, PortalHandleSequence sequence, out NativeList<PortalScene.PortalRaySegment> outSegments)
		{
			Span<PortalHandle> span = sequence.AsSpan();
			int length = span.Length;
			this.raySegmentCache.GetUnsafeList()->m_length = 0;
			UnsafeList<PortalHandle>* unsafeList = this.sequenceHandleCache.GetUnsafeList();
			if (unsafeList->m_capacity < length)
			{
				unsafeList->Resize(length * 2, NativeArrayOptions.UninitializedMemory);
			}
			unsafeList->m_length = length;
			PortalHandle* ptr = unsafeList->Ptr;
			for (int i = 0; i < length; i++)
			{
				PortalHandle portalHandle = *span[i];
				ptr[i] = portalHandle;
			}
			bool result;
			PortalScene.Internal_TraversePortalSequence(this.nativeScene, Unsafe.As<Vector3, float3>(ref start), Unsafe.As<Vector3, float3>(ref end), Unsafe.As<Vector3, float3>(ref realEnd), ref this.raySegmentCache, this.sequenceHandleCache, out result);
			outSegments = this.raySegmentCache;
			return result;
		}

		// Token: 0x06002B02 RID: 11010 RVA: 0x001401E4 File Offset: 0x0013E3E4
		public bool FindPortalsBetween(Vector3 start, Vector3 end, ref List<ValueTuple<PortalHandle, Vector3, float>> hitPortals, bool allowBackfaces = false)
		{
			hitPortals.Clear();
			this.intersections.Clear();
			PortalScene.Internal_FindPortalsBetween(this.nativeScene, Unsafe.As<Vector3, float3>(ref start), Unsafe.As<Vector3, float3>(ref end), ref this.intersections, allowBackfaces);
			foreach (NativePortalIntersection nativePortalIntersection in this.intersections)
			{
				hitPortals.Add(new ValueTuple<PortalHandle, Vector3, float>(nativePortalIntersection.handle, nativePortalIntersection.point, nativePortalIntersection.distance));
			}
			hitPortals.Sort((ValueTuple<PortalHandle, Vector3, float> a, ValueTuple<PortalHandle, Vector3, float> b) => a.Item3.CompareTo(b.Item3));
			return hitPortals.Count > 0;
		}

		// Token: 0x06002B03 RID: 11011 RVA: 0x001402B8 File Offset: 0x0013E4B8
		public bool FindPortalBetween(Vector3 start, Vector3 end, out PortalHandle hitPortal, out Vector3 intersection, out float distance, bool allowBackfaces = false)
		{
			if (this.nativeScene.portals.Length == 0)
			{
				hitPortal = PortalHandle.None;
				intersection = default(Vector3);
				distance = 0f;
				return false;
			}
			this.intersections.Clear();
			PortalScene.Internal_FindPortalsBetween(this.nativeScene, Unsafe.As<Vector3, float3>(ref start), Unsafe.As<Vector3, float3>(ref end), ref this.intersections, false);
			if (this.intersections.IsEmpty)
			{
				hitPortal = PortalHandle.None;
				intersection = default(Vector3);
				distance = 0f;
				return false;
			}
			this.intersections.Sort<NativePortalIntersection>();
			NativePortalIntersection nativePortalIntersection = this.intersections[0];
			hitPortal = nativePortalIntersection.handle;
			intersection = nativePortalIntersection.point;
			distance = nativePortalIntersection.distance;
			return true;
		}

		// Token: 0x06002B04 RID: 11012 RVA: 0x0014038C File Offset: 0x0013E58C
		public unsafe Matrix4x4 GetTravelMatrix(PortalHandle handle)
		{
			NativePortal nativePortal = *this.nativeScene.LookupPortal(handle);
			return nativePortal.travelMatrixManaged;
		}

		// Token: 0x06002B05 RID: 11013 RVA: 0x001403B4 File Offset: 0x0013E5B4
		public Matrix4x4 GetTravelMatrix(in PortalHandleSequence travelHandles)
		{
			Matrix4x4 matrix4x = Matrix4x4.identity;
			int count = travelHandles.Count;
			for (int i = 0; i < count; i++)
			{
				PortalHandle handle = travelHandles[i];
				matrix4x = this.GetTravelMatrix(handle) * matrix4x;
			}
			return matrix4x;
		}

		// Token: 0x06002B06 RID: 11014 RVA: 0x001403F4 File Offset: 0x0013E5F4
		public Matrix4x4 GetTravelMatrix(PortalTraversalV2[] travelHandles)
		{
			Matrix4x4 matrix4x = Matrix4x4.identity;
			int num = travelHandles.Length;
			for (int i = 0; i < num; i++)
			{
				PortalHandle portalHandle = travelHandles[i].portalHandle;
				matrix4x = this.GetTravelMatrix(portalHandle) * matrix4x;
			}
			return matrix4x;
		}

		// Token: 0x06002B07 RID: 11015 RVA: 0x00140433 File Offset: 0x0013E633
		public Portal GetPortalObject(PortalHandle handle)
		{
			return Resources.InstanceIDToObject(handle.instanceId) as Portal;
		}

		// Token: 0x06002B08 RID: 11016 RVA: 0x00140448 File Offset: 0x0013E648
		public string GetPortalName(PortalHandle handle)
		{
			Portal portalObject = this.GetPortalObject(handle);
			if (handle.side != PortalSide.Enter)
			{
				return portalObject.exit.name;
			}
			return portalObject.entry.name;
		}

		// Token: 0x06002B09 RID: 11017 RVA: 0x00140480 File Offset: 0x0013E680
		public void Sync(List<Portal> portals)
		{
			if (this.lastScene.valid)
			{
				this.lastScene.Dispose();
			}
			this.lastScene = this.nativeScene;
			this.identifiers.Clear();
			this.portalIdentifiersLookup.Clear();
			this.nativeScene = NativePortalScene.Create(portals, this.identifiers, this.portalIdentifiersLookup);
			int length = this.nativeScene.portals.Length;
			this.visionPossible.Resize(length * length, NativeArrayOptions.UninitializedMemory);
			this.visionPossible.AsArray().AsSpan().Fill(true);
			if (!this.intersections.IsCreated)
			{
				this.intersections = new NativeList<NativePortalIntersection>(Allocator.Persistent);
			}
			else
			{
				this.intersections.Clear();
			}
			this.portalSequences.Clear();
			this.culledSequences.Clear();
			this.UpdatePortalSequences(0, 0, this.nativeScene.portals);
			if (this.sequenceMatrices.IsCreated)
			{
				this.sequenceMatrices.Dispose();
			}
			this.sequenceMatrices = new NativeArray<float4x4>(this.portalSequences.Count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
			int depth = 2;
			NativeArray<NativePortal> nativeArray = this.nativeScene.portals.AsArray();
			PortalScene.CalculateMatrices(depth, nativeArray, ref this.sequenceMatrices);
		}

		// Token: 0x06002B0A RID: 11018 RVA: 0x001405C0 File Offset: 0x0013E7C0
		public void Dispose()
		{
			if (this.lastScene.valid)
			{
				this.lastScene.Dispose();
			}
			if (this.nativeScene.valid)
			{
				this.nativeScene.Dispose();
			}
			this.sequenceHandleCache.Dispose();
			this.raySegmentCache.Dispose();
			this.sequenceMatrices.Dispose();
			this.visionPossible.Dispose();
			this.intersections.Dispose();
		}

		// Token: 0x06002B0B RID: 11019 RVA: 0x00140634 File Offset: 0x0013E834
		[BurstCompile]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal static void CalculateMatrices$BurstManaged(int depth, in NativeArray<NativePortal> singleMatrices, ref NativeArray<float4x4> matrices)
		{
			NativeArray<NativePortal> nativeArray = singleMatrices;
			int length = nativeArray.Length;
			int num = 0;
			int num2 = length;
			int num3 = length;
			for (int i = 0; i <= depth; i++)
			{
				if (i == 0)
				{
					matrices[0] = float4x4.identity;
				}
				else if (i == 1)
				{
					for (int j = 0; j < length; j++)
					{
						int index = j + 1;
						nativeArray = singleMatrices;
						matrices[index] = nativeArray[j].travelMatrix;
					}
					num = 1;
					num2 = length + 1;
					num3 = length;
				}
				else
				{
					for (int k = 0; k < num3; k++)
					{
						float4x4 b = matrices[num + k];
						for (int l = 0; l < length; l++)
						{
							int num4 = num2 + k * length + l;
							int index2 = num4;
							nativeArray = singleMatrices;
							matrices[index2] = math.mul(nativeArray[l].travelMatrix, b);
						}
					}
					num3 *= length;
					num = num2;
					num2 += num3;
				}
			}
		}

		// Token: 0x06002B0C RID: 11020 RVA: 0x00140728 File Offset: 0x0013E928
		[BurstCompile]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal static void Internal_FindCrossedPortals$BurstManaged(in NativePortalScene lastScene, in NativePortalScene currentScene, in float3 a, in float3 b, ref NativeList<NativePortalIntersection> intersections)
		{
			float3 @float = b - a;
			int length = currentScene.portals.Length;
			for (int i = 0; i < length; i++)
			{
				NativeList<NativePortal> portals = currentScene.portals;
				NativePortal nativePortal = portals[i];
				NativePortal nativePortal2 = nativePortal;
				if (lastScene.valid)
				{
					NativePortalScene nativePortalScene = lastScene;
					ref NativePortal ptr = ref nativePortalScene.LookupPortal(nativePortal.handle);
					if (ptr.valid)
					{
						nativePortal2 = ptr;
					}
				}
				float4x4 toWorld = nativePortal.transform.toWorld;
				float4x4 toWorld2 = nativePortal2.transform.toWorld;
				float3 xyz = toWorld.c3.xyz;
				float3 xyz2 = toWorld2.c3.xyz;
				float3 float2 = math.normalizesafe(toWorld.c2.xyz, default(float3));
				float3 float3 = math.normalizesafe(toWorld2.c2.xyz, default(float3));
				quaternion quaternion = math.quaternion(toWorld2);
				quaternion quaternion2 = math.quaternion(toWorld);
				float3 x = math.normalizesafe(math.mul(quaternion2, math.inverse(quaternion)).value.xyz, default(float3));
				float3 lhs = @float;
				float3 rhs = xyz - xyz2;
				float3 x2 = lhs - rhs;
				float num = math.dot(a - xyz2, float3);
				float num2 = math.dot(b - xyz, float2);
				bool flag = num <= 0.001f && num2 > -0.001f && (num * num2 < 0f || (num <= 0f && num2 > 0f));
				if (math.abs(num) <= 5f && flag && num * num2 <= 0f)
				{
					float num3 = 0.5f;
					for (int j = 0; j < 20; j++)
					{
						float3 rhs2 = math.lerp(xyz2, xyz, num3);
						float3 lhs2 = math.lerp(a, b, num3);
						float3 y = math.normalizesafe(math.lerp(float3, float2, num3), default(float3));
						float3 x3 = lhs2 - rhs2;
						float num4 = math.dot(x3, y);
						float num5 = math.dot(x2, y);
						float3 y2 = math.cross(x, y);
						float num6 = math.dot(x3, y2);
						float num7 = num5 + num6;
						if (math.abs(num7) < 0.0001f)
						{
							break;
						}
						num3 = math.clamp(num3 - num4 / num7, 0f, 1f);
						if (math.abs(num4) < 0.001f)
						{
							break;
						}
					}
					float3 translation = math.lerp(xyz2, xyz, num3);
					float3 float4 = math.lerp(a, b, num3);
					quaternion rotation = math.slerp(quaternion, quaternion2, num3);
					float3 float5 = math.transform(math.fastinverse(new float4x4(rotation, translation)), float4);
					if (math.abs(float5.x) <= nativePortal.dimensions.x / 2f && math.abs(float5.y) <= nativePortal.dimensions.y / 2f)
					{
						NativePortalIntersection nativePortalIntersection = default(NativePortalIntersection);
						nativePortalIntersection.handle = nativePortal.handle;
						nativePortalIntersection.distance = math.length(b - a) * num3;
						nativePortalIntersection.point = float4;
						intersections.Add(nativePortalIntersection);
					}
				}
			}
		}

		// Token: 0x06002B0D RID: 11021 RVA: 0x00140A90 File Offset: 0x0013EC90
		[BurstCompile]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal static void Internal_FindPortalsBetween$BurstManaged(in NativePortalScene currentScene, in float3 start, in float3 end, ref NativeList<NativePortalIntersection> intersections, bool allowBackfaces = false)
		{
			PortalRay portalRay = new PortalRay(start, end);
			NativeList<NativePortal> portals = currentScene.portals;
			foreach (NativePortal nativePortal in portals)
			{
				NativePortalIntersection nativePortalIntersection;
				if (nativePortal.Raycast(portalRay, out nativePortalIntersection, allowBackfaces))
				{
					intersections.Add(nativePortalIntersection);
				}
			}
		}

		// Token: 0x06002B0E RID: 11022 RVA: 0x00140B0C File Offset: 0x0013ED0C
		[BurstCompile]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static void Internal_TraversePortalSequence$BurstManaged(in NativePortalScene currentScene, in float3 start, in float3 end, in float3 realEnd, ref NativeList<PortalScene.PortalRaySegment> segments, in NativeList<PortalHandle> handles, out bool result)
		{
			result = true;
			PortalRay portalRay = new PortalRay(start, end);
			NativeList<PortalHandle> nativeList = handles;
			PortalScene.PortalRaySegment portalRaySegment;
			foreach (PortalHandle portalHandle in nativeList)
			{
				NativePortalScene nativePortalScene = currentScene;
				NativePortal nativePortal = *nativePortalScene.LookupPortal(portalHandle);
				if (nativePortal.valid)
				{
					NativePortalIntersection nativePortalIntersection;
					if (!nativePortal.Raycast(portalRay, out nativePortalIntersection, false))
					{
						result = false;
						return;
					}
					float num = nativePortalIntersection.distance * nativePortalIntersection.distance;
					if (num > portalRay.distanceSq)
					{
						result = false;
						return;
					}
					portalRaySegment = new PortalScene.PortalRaySegment
					{
						start = portalRay.start,
						end = nativePortalIntersection.point,
						direction = portalRay.direction,
						handle = nativePortal.handle
					};
					PortalScene.PortalRaySegment portalRaySegment2 = portalRaySegment;
					segments.Add(portalRaySegment2);
					float4x4 travelMatrix = nativePortal.travelMatrix;
					float3 start2 = math.transform(travelMatrix, nativePortalIntersection.point);
					float3 direction = math.rotate(travelMatrix, portalRay.direction);
					portalRay.start = start2;
					portalRay.direction = direction;
					portalRay.distanceSq -= num;
				}
			}
			portalRaySegment = default(PortalScene.PortalRaySegment);
			portalRaySegment.start = portalRay.start;
			portalRaySegment.end = realEnd;
			portalRaySegment.direction = portalRay.direction;
			portalRaySegment.handle = PortalHandle.None;
			segments.Add(portalRaySegment);
		}

		// Token: 0x0400352C RID: 13612
		public const int visionPortalDepth = 2;

		// Token: 0x0400352D RID: 13613
		public List<PortalIdentifier> identifiers = new List<PortalIdentifier>();

		// Token: 0x0400352E RID: 13614
		public Dictionary<PortalHandle, PortalIdentifier> portalIdentifiersLookup = new Dictionary<PortalHandle, PortalIdentifier>();

		// Token: 0x0400352F RID: 13615
		public List<PortalHandleSequence> portalSequences = new List<PortalHandleSequence>();

		// Token: 0x04003530 RID: 13616
		public List<bool> culledSequences = new List<bool>();

		// Token: 0x04003531 RID: 13617
		public NativeArray<float4x4> sequenceMatrices;

		// Token: 0x04003532 RID: 13618
		private NativeList<PortalHandle> sequenceHandleCache;

		// Token: 0x04003533 RID: 13619
		private NativeList<PortalScene.PortalRaySegment> raySegmentCache;

		// Token: 0x04003534 RID: 13620
		public NativeList<bool> visionPossible;

		// Token: 0x04003535 RID: 13621
		public NativePortalScene lastScene;

		// Token: 0x04003536 RID: 13622
		public NativePortalScene nativeScene;

		// Token: 0x04003537 RID: 13623
		private PortalVisionJob visionJob;

		// Token: 0x04003538 RID: 13624
		private NativeList<NativePortalIntersection> intersections;

		// Token: 0x02000700 RID: 1792
		public struct PortalRaySegment
		{
			// Token: 0x04003539 RID: 13625
			public PortalHandle handle;

			// Token: 0x0400353A RID: 13626
			public float3 start;

			// Token: 0x0400353B RID: 13627
			public float3 end;

			// Token: 0x0400353C RID: 13628
			public float3 direction;
		}

		// Token: 0x02000702 RID: 1794
		// (Invoke) Token: 0x06002B14 RID: 11028
		internal delegate void CalculateMatrices_00002A31$PostfixBurstDelegate(int depth, in NativeArray<NativePortal> singleMatrices, ref NativeArray<float4x4> matrices);

		// Token: 0x02000703 RID: 1795
		internal static class CalculateMatrices_00002A31$BurstDirectCall
		{
			// Token: 0x06002B17 RID: 11031 RVA: 0x00140CD8 File Offset: 0x0013EED8
			[BurstDiscard]
			private unsafe static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (PortalScene.CalculateMatrices_00002A31$BurstDirectCall.Pointer == 0)
				{
					PortalScene.CalculateMatrices_00002A31$BurstDirectCall.Pointer = BurstCompiler.GetILPPMethodFunctionPointer2(PortalScene.CalculateMatrices_00002A31$BurstDirectCall.DeferredCompilation, methodof(PortalScene.CalculateMatrices$BurstManaged(int, NativeArray<NativePortal>*, NativeArray<float4x4>*)).MethodHandle, typeof(PortalScene.CalculateMatrices_00002A31$PostfixBurstDelegate).TypeHandle);
				}
				A_0 = PortalScene.CalculateMatrices_00002A31$BurstDirectCall.Pointer;
			}

			// Token: 0x06002B18 RID: 11032 RVA: 0x00140D04 File Offset: 0x0013EF04
			private static IntPtr GetFunctionPointer()
			{
				IntPtr result = (IntPtr)0;
				PortalScene.CalculateMatrices_00002A31$BurstDirectCall.GetFunctionPointerDiscard(ref result);
				return result;
			}

			// Token: 0x06002B19 RID: 11033 RVA: 0x00140D1C File Offset: 0x0013EF1C
			public unsafe static void Constructor()
			{
				PortalScene.CalculateMatrices_00002A31$BurstDirectCall.DeferredCompilation = BurstCompiler.CompileILPPMethod2(methodof(PortalScene.CalculateMatrices(int, NativeArray<NativePortal>*, NativeArray<float4x4>*)).MethodHandle);
			}

			// Token: 0x06002B1A RID: 11034 RVA: 0x00004B1B File Offset: 0x00002D1B
			public static void Initialize()
			{
			}

			// Token: 0x06002B1B RID: 11035 RVA: 0x00140D2D File Offset: 0x0013EF2D
			// Note: this type is marked as 'beforefieldinit'.
			static CalculateMatrices_00002A31$BurstDirectCall()
			{
				PortalScene.CalculateMatrices_00002A31$BurstDirectCall.Constructor();
			}

			// Token: 0x06002B1C RID: 11036 RVA: 0x00140D34 File Offset: 0x0013EF34
			public static void Invoke(int depth, in NativeArray<NativePortal> singleMatrices, ref NativeArray<float4x4> matrices)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = PortalScene.CalculateMatrices_00002A31$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						calli(System.Void(System.Int32,Unity.Collections.NativeArray`1<ULTRAKILL.Portal.Native.NativePortal>&,Unity.Collections.NativeArray`1<Unity.Mathematics.float4x4>&), depth, ref singleMatrices, ref matrices, functionPointer);
						return;
					}
				}
				PortalScene.CalculateMatrices$BurstManaged(depth, singleMatrices, ref matrices);
			}

			// Token: 0x04003540 RID: 13632
			private static IntPtr Pointer;

			// Token: 0x04003541 RID: 13633
			private static IntPtr DeferredCompilation;
		}

		// Token: 0x02000704 RID: 1796
		// (Invoke) Token: 0x06002B1E RID: 11038
		internal delegate void Internal_FindCrossedPortals_00002A36$PostfixBurstDelegate(in NativePortalScene lastScene, in NativePortalScene currentScene, in float3 a, in float3 b, ref NativeList<NativePortalIntersection> intersections);

		// Token: 0x02000705 RID: 1797
		internal static class Internal_FindCrossedPortals_00002A36$BurstDirectCall
		{
			// Token: 0x06002B21 RID: 11041 RVA: 0x00140D69 File Offset: 0x0013EF69
			[BurstDiscard]
			private unsafe static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (PortalScene.Internal_FindCrossedPortals_00002A36$BurstDirectCall.Pointer == 0)
				{
					PortalScene.Internal_FindCrossedPortals_00002A36$BurstDirectCall.Pointer = BurstCompiler.GetILPPMethodFunctionPointer2(PortalScene.Internal_FindCrossedPortals_00002A36$BurstDirectCall.DeferredCompilation, methodof(PortalScene.Internal_FindCrossedPortals$BurstManaged(NativePortalScene*, NativePortalScene*, float3*, float3*, NativeList<NativePortalIntersection>*)).MethodHandle, typeof(PortalScene.Internal_FindCrossedPortals_00002A36$PostfixBurstDelegate).TypeHandle);
				}
				A_0 = PortalScene.Internal_FindCrossedPortals_00002A36$BurstDirectCall.Pointer;
			}

			// Token: 0x06002B22 RID: 11042 RVA: 0x00140D98 File Offset: 0x0013EF98
			private static IntPtr GetFunctionPointer()
			{
				IntPtr result = (IntPtr)0;
				PortalScene.Internal_FindCrossedPortals_00002A36$BurstDirectCall.GetFunctionPointerDiscard(ref result);
				return result;
			}

			// Token: 0x06002B23 RID: 11043 RVA: 0x00140DB0 File Offset: 0x0013EFB0
			public unsafe static void Constructor()
			{
				PortalScene.Internal_FindCrossedPortals_00002A36$BurstDirectCall.DeferredCompilation = BurstCompiler.CompileILPPMethod2(methodof(PortalScene.Internal_FindCrossedPortals(NativePortalScene*, NativePortalScene*, float3*, float3*, NativeList<NativePortalIntersection>*)).MethodHandle);
			}

			// Token: 0x06002B24 RID: 11044 RVA: 0x00004B1B File Offset: 0x00002D1B
			public static void Initialize()
			{
			}

			// Token: 0x06002B25 RID: 11045 RVA: 0x00140DC1 File Offset: 0x0013EFC1
			// Note: this type is marked as 'beforefieldinit'.
			static Internal_FindCrossedPortals_00002A36$BurstDirectCall()
			{
				PortalScene.Internal_FindCrossedPortals_00002A36$BurstDirectCall.Constructor();
			}

			// Token: 0x06002B26 RID: 11046 RVA: 0x00140DC8 File Offset: 0x0013EFC8
			public static void Invoke(in NativePortalScene lastScene, in NativePortalScene currentScene, in float3 a, in float3 b, ref NativeList<NativePortalIntersection> intersections)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = PortalScene.Internal_FindCrossedPortals_00002A36$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						calli(System.Void(ULTRAKILL.Portal.Native.NativePortalScene&,ULTRAKILL.Portal.Native.NativePortalScene&,Unity.Mathematics.float3&,Unity.Mathematics.float3&,Unity.Collections.NativeList`1<ULTRAKILL.Portal.Native.NativePortalIntersection>&), ref lastScene, ref currentScene, ref a, ref b, ref intersections, functionPointer);
						return;
					}
				}
				PortalScene.Internal_FindCrossedPortals$BurstManaged(lastScene, currentScene, a, b, ref intersections);
			}

			// Token: 0x04003542 RID: 13634
			private static IntPtr Pointer;

			// Token: 0x04003543 RID: 13635
			private static IntPtr DeferredCompilation;
		}

		// Token: 0x02000706 RID: 1798
		// (Invoke) Token: 0x06002B28 RID: 11048
		internal delegate void Internal_FindPortalsBetween_00002A39$PostfixBurstDelegate(in NativePortalScene currentScene, in float3 start, in float3 end, ref NativeList<NativePortalIntersection> intersections, bool allowBackfaces = false);

		// Token: 0x02000707 RID: 1799
		internal static class Internal_FindPortalsBetween_00002A39$BurstDirectCall
		{
			// Token: 0x06002B2B RID: 11051 RVA: 0x00140E03 File Offset: 0x0013F003
			[BurstDiscard]
			private unsafe static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (PortalScene.Internal_FindPortalsBetween_00002A39$BurstDirectCall.Pointer == 0)
				{
					PortalScene.Internal_FindPortalsBetween_00002A39$BurstDirectCall.Pointer = BurstCompiler.GetILPPMethodFunctionPointer2(PortalScene.Internal_FindPortalsBetween_00002A39$BurstDirectCall.DeferredCompilation, methodof(PortalScene.Internal_FindPortalsBetween$BurstManaged(NativePortalScene*, float3*, float3*, NativeList<NativePortalIntersection>*, bool)).MethodHandle, typeof(PortalScene.Internal_FindPortalsBetween_00002A39$PostfixBurstDelegate).TypeHandle);
				}
				A_0 = PortalScene.Internal_FindPortalsBetween_00002A39$BurstDirectCall.Pointer;
			}

			// Token: 0x06002B2C RID: 11052 RVA: 0x00140E30 File Offset: 0x0013F030
			private static IntPtr GetFunctionPointer()
			{
				IntPtr result = (IntPtr)0;
				PortalScene.Internal_FindPortalsBetween_00002A39$BurstDirectCall.GetFunctionPointerDiscard(ref result);
				return result;
			}

			// Token: 0x06002B2D RID: 11053 RVA: 0x00140E48 File Offset: 0x0013F048
			public unsafe static void Constructor()
			{
				PortalScene.Internal_FindPortalsBetween_00002A39$BurstDirectCall.DeferredCompilation = BurstCompiler.CompileILPPMethod2(methodof(PortalScene.Internal_FindPortalsBetween(NativePortalScene*, float3*, float3*, NativeList<NativePortalIntersection>*, bool)).MethodHandle);
			}

			// Token: 0x06002B2E RID: 11054 RVA: 0x00004B1B File Offset: 0x00002D1B
			public static void Initialize()
			{
			}

			// Token: 0x06002B2F RID: 11055 RVA: 0x00140E59 File Offset: 0x0013F059
			// Note: this type is marked as 'beforefieldinit'.
			static Internal_FindPortalsBetween_00002A39$BurstDirectCall()
			{
				PortalScene.Internal_FindPortalsBetween_00002A39$BurstDirectCall.Constructor();
			}

			// Token: 0x06002B30 RID: 11056 RVA: 0x00140E60 File Offset: 0x0013F060
			public static void Invoke(in NativePortalScene currentScene, in float3 start, in float3 end, ref NativeList<NativePortalIntersection> intersections, bool allowBackfaces = false)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = PortalScene.Internal_FindPortalsBetween_00002A39$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						calli(System.Void(ULTRAKILL.Portal.Native.NativePortalScene&,Unity.Mathematics.float3&,Unity.Mathematics.float3&,Unity.Collections.NativeList`1<ULTRAKILL.Portal.Native.NativePortalIntersection>&,System.Boolean), ref currentScene, ref start, ref end, ref intersections, allowBackfaces, functionPointer);
						return;
					}
				}
				PortalScene.Internal_FindPortalsBetween$BurstManaged(currentScene, start, end, ref intersections, allowBackfaces);
			}

			// Token: 0x04003544 RID: 13636
			private static IntPtr Pointer;

			// Token: 0x04003545 RID: 13637
			private static IntPtr DeferredCompilation;
		}

		// Token: 0x02000708 RID: 1800
		// (Invoke) Token: 0x06002B32 RID: 11058
		internal delegate void Internal_TraversePortalSequence_00002A3A$PostfixBurstDelegate(in NativePortalScene currentScene, in float3 start, in float3 end, in float3 realEnd, ref NativeList<PortalScene.PortalRaySegment> segments, in NativeList<PortalHandle> handles, out bool result);

		// Token: 0x02000709 RID: 1801
		internal static class Internal_TraversePortalSequence_00002A3A$BurstDirectCall
		{
			// Token: 0x06002B35 RID: 11061 RVA: 0x00140E9B File Offset: 0x0013F09B
			[BurstDiscard]
			private unsafe static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (PortalScene.Internal_TraversePortalSequence_00002A3A$BurstDirectCall.Pointer == 0)
				{
					PortalScene.Internal_TraversePortalSequence_00002A3A$BurstDirectCall.Pointer = BurstCompiler.GetILPPMethodFunctionPointer2(PortalScene.Internal_TraversePortalSequence_00002A3A$BurstDirectCall.DeferredCompilation, methodof(PortalScene.Internal_TraversePortalSequence$BurstManaged(NativePortalScene*, float3*, float3*, float3*, NativeList<PortalScene.PortalRaySegment>*, NativeList<PortalHandle>*, bool*)).MethodHandle, typeof(PortalScene.Internal_TraversePortalSequence_00002A3A$PostfixBurstDelegate).TypeHandle);
				}
				A_0 = PortalScene.Internal_TraversePortalSequence_00002A3A$BurstDirectCall.Pointer;
			}

			// Token: 0x06002B36 RID: 11062 RVA: 0x00140EC8 File Offset: 0x0013F0C8
			private static IntPtr GetFunctionPointer()
			{
				IntPtr result = (IntPtr)0;
				PortalScene.Internal_TraversePortalSequence_00002A3A$BurstDirectCall.GetFunctionPointerDiscard(ref result);
				return result;
			}

			// Token: 0x06002B37 RID: 11063 RVA: 0x00140EE0 File Offset: 0x0013F0E0
			public unsafe static void Constructor()
			{
				PortalScene.Internal_TraversePortalSequence_00002A3A$BurstDirectCall.DeferredCompilation = BurstCompiler.CompileILPPMethod2(methodof(PortalScene.Internal_TraversePortalSequence(NativePortalScene*, float3*, float3*, float3*, NativeList<PortalScene.PortalRaySegment>*, NativeList<PortalHandle>*, bool*)).MethodHandle);
			}

			// Token: 0x06002B38 RID: 11064 RVA: 0x00004B1B File Offset: 0x00002D1B
			public static void Initialize()
			{
			}

			// Token: 0x06002B39 RID: 11065 RVA: 0x00140EF1 File Offset: 0x0013F0F1
			// Note: this type is marked as 'beforefieldinit'.
			static Internal_TraversePortalSequence_00002A3A$BurstDirectCall()
			{
				PortalScene.Internal_TraversePortalSequence_00002A3A$BurstDirectCall.Constructor();
			}

			// Token: 0x06002B3A RID: 11066 RVA: 0x00140EF8 File Offset: 0x0013F0F8
			public static void Invoke(in NativePortalScene currentScene, in float3 start, in float3 end, in float3 realEnd, ref NativeList<PortalScene.PortalRaySegment> segments, in NativeList<PortalHandle> handles, out bool result)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = PortalScene.Internal_TraversePortalSequence_00002A3A$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						calli(System.Void(ULTRAKILL.Portal.Native.NativePortalScene&,Unity.Mathematics.float3&,Unity.Mathematics.float3&,Unity.Mathematics.float3&,Unity.Collections.NativeList`1<ULTRAKILL.Portal.PortalScene/PortalRaySegment>&,Unity.Collections.NativeList`1<ULTRAKILL.Portal.PortalHandle>&,System.Boolean&), ref currentScene, ref start, ref end, ref realEnd, ref segments, ref handles, ref result, functionPointer);
						return;
					}
				}
				PortalScene.Internal_TraversePortalSequence$BurstManaged(currentScene, start, end, realEnd, ref segments, handles, out result);
			}

			// Token: 0x04003546 RID: 13638
			private static IntPtr Pointer;

			// Token: 0x04003547 RID: 13639
			private static IntPtr DeferredCompilation;
		}
	}
}
