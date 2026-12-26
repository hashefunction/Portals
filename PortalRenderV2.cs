using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using ULTRAKILL.Portal.Native;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Mathematics;
using Unity.Mathematics.Geometry;
using UnityEngine;
using UnityEngine.Rendering;

namespace ULTRAKILL.Portal
{
	// Token: 0x020006E6 RID: 1766
	[BurstCompile]
	public class PortalRenderV2 : MonoBehaviour
	{
		// Token: 0x06002A76 RID: 10870
		[DllImport("SameFrameReadback")]
		private static extern void BeginReadback_NonBlocking(IntPtr sourceTexture);

		// Token: 0x06002A77 RID: 10871
		[DllImport("SameFrameReadback")]
		private unsafe static extern void GetData_Blocking(long* result);

		// Token: 0x06002A78 RID: 10872
		[DllImport("SameFrameReadback")]
		private static extern IntPtr GetRenderEventFunc();

		// Token: 0x06002A79 RID: 10873
		[DllImport("SameFrameReadback")]
		private static extern IntPtr GetRenderEventAndDataFunc();

		// Token: 0x06002A7A RID: 10874 RVA: 0x0013BA4C File Offset: 0x00139C4C
		private void Start()
		{
			this.InitializeMesh();
			this.pph = MonoSingleton<PostProcessV2_Handler>.Instance;
			RenderTexture mainTex = this.pph.mainTex;
			this.globalPortalLightPositions = new Vector4[16];
			this.globalPortalLightAttens = new Vector4[16];
			this.globalPortalLightColors = new Vector4[16];
			this.globalPortalLightDirs = new Vector4[16];
			this.globalPortalLightPlanes = new Vector4[16];
			this.prepassPortals = new NativeList<PortalRenderV2.PrepassData>(128, Allocator.Persistent);
			this.onscreenPortalData = new NativeList<PortalRenderV2.OnscreenPortalData>(128, Allocator.Persistent);
			this.indexCache = new NativeList<int>(128, Allocator.Persistent);
			this.portalVisibility = new NativeArray<bool>(256, Allocator.Persistent, NativeArrayOptions.ClearMemory);
			this.cullingFrusta = new NativeList<float4x4>(64, Allocator.Persistent);
			this.textureStoreMap = new NativeHashMap<int, ushort>(64, Allocator.Persistent);
			this.renderDatas = new NativeList<PortalRenderV2.RenderData>(256, Allocator.Persistent);
			PortalRenderV2.portalViewStack = new NativeList<PortalRenderV2.PortalView>(256, Allocator.Persistent);
			this.vertexDescriptor = new VertexAttributeDescriptor[]
			{
				new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3, 0),
				new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float16, 2, 0)
			};
			Shader.EnableKeyword("PORTAL_LIGHTS");
		}

		// Token: 0x06002A7B RID: 10875 RVA: 0x0013BB92 File Offset: 0x00139D92
		private void InitializeMesh()
		{
			this.totalPortalMesh = new Mesh();
			this.totalPortalMesh.MarkDynamic();
		}

		// Token: 0x06002A7C RID: 10876 RVA: 0x0013BBAA File Offset: 0x00139DAA
		private void OnDisable()
		{
			Shader.DisableKeyword("PORTAL_LIGHTS");
		}

		// Token: 0x06002A7D RID: 10877 RVA: 0x0013BBB8 File Offset: 0x00139DB8
		private void OnDestroy()
		{
			this.onscreenPortalData.Dispose();
			this.portalVisibility.Dispose();
			this.cullingFrusta.Dispose();
			this.textureStoreMap.Dispose();
			this.renderDatas.Dispose();
			this.prepassPortals.Dispose();
			PortalRenderV2.portalViewStack.Dispose();
			this.indexCache.Dispose();
			Shader.DisableKeyword("PORTAL_LIGHTS");
		}

		// Token: 0x06002A7E RID: 10878 RVA: 0x0013BC28 File Offset: 0x00139E28
		public unsafe void Setup(PortalScene portalScene, Camera mainCamera, Camera portalCamera)
		{
			this.scene = portalScene;
			this.mainCam = mainCamera;
			this.portalCam = portalCamera;
			this.renderDatas.Clear();
			this.prepassPortals.Clear();
			this.onscreenPortalData.Clear();
			this.cullingFrusta.Clear();
			if (this.scene.nativeScene.renderPortals.Length == 0)
			{
				return;
			}
			this.portalCam.CopyFrom(this.mainCam);
			this.portalCam.useOcclusionCulling = false;
			Vector3 position;
			Quaternion rotation;
			this.mainCam.transform.GetPositionAndRotation(out position, out rotation);
			this.portalCam.transform.SetPositionAndRotation(position, rotation);
			this.maxDistance = (RenderSettings.fog ? RenderSettings.fogEndDistance : 99999f);
			this.Initialize(false);
			Span<NativePortal> span = this.scene.nativeScene.renderPortals.AsArray().AsSpan();
			int length = span.Length;
			int vertexCount = length * 4;
			int indexCount = length * 6;
			Mesh.MeshDataArray data = Mesh.AllocateWritableMeshData(1);
			Mesh.MeshData meshData = data[0];
			meshData.SetVertexBufferParams(vertexCount, this.vertexDescriptor);
			meshData.SetIndexBufferParams(indexCount, IndexFormat.UInt16);
			SubMeshDescriptor[] array;
			SubMeshDescriptor* subMeshes;
			if ((array = new SubMeshDescriptor[length + 1]) == null || array.Length == 0)
			{
				subMeshes = null;
			}
			else
			{
				subMeshes = &array[0];
			}
			fixed (NativePortal* pinnableReference = span.GetPinnableReference())
			{
				NativePortal* portalsSpan = pinnableReference;
				int length2 = span.Length;
				PortalRenderV2.RebuildMesh(portalsSpan, length2, subMeshes, ref meshData);
			}
			array = null;
			Mesh.ApplyAndDisposeWritableMeshData(data, this.totalPortalMesh, MeshUpdateFlags.Default);
			this.defaultProjectionMatrix = this.mainCam.projectionMatrix;
			this.defaultProjectionMatrixMirrored = math.mul(PortalRenderV2.mirrorMatrix, this.defaultProjectionMatrix);
			this.defaultProjectionMatrixGPU = GL.GetGPUProjectionMatrix(this.defaultProjectionMatrix, true);
			this.defaultFogData = new FogData
			{
				useFog = (RenderSettings.fog ? 1 : 0),
				fogColor = RenderSettings.fogColor,
				fogStart = RenderSettings.fogStartDistance,
				fogEnd = RenderSettings.fogEndDistance
			};
			CameraData cameraData = CameraData.FromCamera(this.mainCam);
			this.textureStoreMap.Clear();
			PortalRenderV2.portalViewStack.Clear();
			PortalRenderV2.PortalView portalView = default(PortalRenderV2.PortalView);
			portalView.camData = cameraData;
			portalView.depth = 0;
			portalView.maxDepth = 4;
			portalView.parentHandleIndex = ushort.MaxValue;
			portalView.parentOnscreenIndex = -1;
			portalView.ignoreIndex = -1;
			portalView.inMirroredSpace = false;
			portalView.parentViewMatrix = float4x4.identity;
			portalView.clipPlane = new float4(-cameraData.Forward, -math.dot(-cameraData.Forward, cameraData.Position));
			portalView.parentClipPlane = float4.zero;
			portalView.lastFogData = this.defaultFogData;
			PortalRenderV2.portalViewStack.Add(portalView);
			float3[] array2;
			float3* ptr;
			if ((array2 = this.clipBufferA) == null || array2.Length == 0)
			{
				ptr = null;
			}
			else
			{
				ptr = &array2[0];
			}
			float3[] array3;
			float3* ptr2;
			if ((array3 = this.clipBufferB) == null || array3.Length == 0)
			{
				ptr2 = null;
			}
			else
			{
				ptr2 = &array3[0];
			}
			float4[] array4;
			float4* ptr3;
			if ((array4 = this.frustumPlanesF4) == null || array4.Length == 0)
			{
				ptr3 = null;
			}
			else
			{
				ptr3 = &array4[0];
			}
			PortalScene portalScene2 = this.scene;
			int cullingMask = this.mainCam.cullingMask;
			float num = this.maxDistance;
			float farClipPlane = this.mainCam.farClipPlane;
			int num2 = this.screenArea;
			float num3 = this.minPortalPixelArea;
			bool flag = this.doOcclusionPass;
			float4x4 float4x = this.defaultProjectionMatrixGPU;
			float4x4 float4x2 = this.defaultProjectionMatrix;
			PortalRenderV2.BurstRenderData(portalScene2.nativeScene, cullingMask, this.defaultFogData, num, farClipPlane, num2, num3, flag, float4x, float4x2, PortalRenderV2.mirrorMatrix, ref PortalRenderV2.portalViewStack, ref this.prepassPortals, ref this.onscreenPortalData, ref this.cullingFrusta, ref this.textureStoreMap, ptr, ptr2, ptr3, ref this.renderDatas);
			array4 = null;
			array3 = null;
			array2 = null;
			foreach (KVPair<int, ushort> kvpair in this.textureStoreMap)
			{
				int key = kvpair.Key;
				ushort currentOnscreenIndex = *kvpair.Value;
				PortalHandle handle = this.scene.nativeScene.renderPortals[key].handle;
				this.scene.GetPortalObject(handle).SetNeedToStoreTexture((int)currentOnscreenIndex, handle.side);
			}
			this.indexCache.Clear();
			this.indexCache.ResizeUninitialized(this.onscreenPortalData.Length);
			NativeArray<PortalRenderV2.OnscreenPortalData> nativeArray = this.onscreenPortalData.AsArray();
			NativeArray<int> nativeArray2 = this.indexCache.AsArray();
			PortalRenderV2.SortPortals(ref nativeArray, ref nativeArray2);
			this.DepthPrepass();
		}

		// Token: 0x06002A7F RID: 10879 RVA: 0x0013C0CC File Offset: 0x0013A2CC
		private unsafe void MOCTestDrawScene()
		{
			MaskedOcclusionCulling maskedOcclusionCulling = new MaskedOcclusionCulling();
			uint num = 1920U;
			uint num2 = 1080U;
			maskedOcclusionCulling.SetResolution(num, num2);
			maskedOcclusionCulling.SetNearClipPlane(1f);
			maskedOcclusionCulling.ClearBuffer();
			Matrix4x4 lhs = GL.GetGPUProjectionMatrix(this.mainCam.projectionMatrix, true) * this.mainCam.worldToCameraMatrix;
			Vector3[] vertices = this.occluderMesh.vertices;
			Vector4[] array = new Vector4[vertices.Length];
			for (int i = 0; i < vertices.Length; i++)
			{
				array[i] = lhs * new Vector4(vertices[i].x, vertices[i].y, vertices[i].z, 1f);
			}
			int[] triangles = this.occluderMesh.triangles;
			uint[] array2 = new uint[triangles.Length];
			for (int j = 0; j < triangles.Length; j++)
			{
				array2[j] = (uint)triangles[j];
			}
			if (this.testOcclusionMap == null)
			{
				this.testOcclusionMap = new Texture2D((int)num, (int)num2, TextureFormat.RFloat, false, true);
				this.texArray = new float[num * num2];
			}
			Vector4[] array3;
			Vector4* inVtx;
			if ((array3 = array) == null || array3.Length == 0)
			{
				inVtx = null;
			}
			else
			{
				inVtx = &array3[0];
			}
			uint[] array4;
			uint* inTris;
			if ((array4 = array2) == null || array4.Length == 0)
			{
				inTris = null;
			}
			else
			{
				inTris = &array4[0];
			}
			maskedOcclusionCulling.RenderTriangles((float*)inVtx, inTris, triangles.Length / 3, null, MaskedOcclusionCulling.BackfaceWinding.Clockwise, MaskedOcclusionCulling.ClipPlanes.None);
			array4 = null;
			array3 = null;
		}

		// Token: 0x06002A80 RID: 10880 RVA: 0x0013C254 File Offset: 0x0013A454
		internal void AddPortalAwareLight(Light thisLight, PortalRenderV2.PortalLightType lightType)
		{
			int count = this.tempPortalLights.Count;
			for (int i = 0; i < count; i++)
			{
				if (this.tempPortalLights[i].Item1 == thisLight)
				{
					return;
				}
			}
			this.tempPortalLights.Add(new ValueTuple<Light, PortalRenderV2.PortalLightType>(thisLight, lightType));
		}

		// Token: 0x06002A81 RID: 10881 RVA: 0x0013C2A8 File Offset: 0x0013A4A8
		private unsafe void UpdatePortalLights()
		{
			PlayerMovementParenting playerMovementParenting;
			if (MonoSingleton<PlayerMovementParenting>.TryGetInstance(out playerMovementParenting))
			{
				GameObject gameObject = playerMovementParenting.gameObject;
				this.tempPortalLights.Sort(([TupleElementNames(new string[]
				{
					"light",
					"type"
				})] ValueTuple<Light, PortalRenderV2.PortalLightType> a, [TupleElementNames(new string[]
				{
					"light",
					"type"
				})] ValueTuple<Light, PortalRenderV2.PortalLightType> b) => b.Item2.CompareTo(a.Item2));
				for (int i = this.tempPortalLights.Count - 1; i >= 0; i--)
				{
					Light item = this.tempPortalLights[i].Item1;
					if (!item || !item.isActiveAndEnabled)
					{
						this.tempPortalLights.RemoveAt(i);
					}
				}
				foreach (Light light in gameObject.GetComponentsInChildren<Light>(false))
				{
					if (light.enabled && !this.tempPortalLights.Contains(new ValueTuple<Light, PortalRenderV2.PortalLightType>(light, PortalRenderV2.PortalLightType.Player)))
					{
						this.tempPortalLights.Add(new ValueTuple<Light, PortalRenderV2.PortalLightType>(light, PortalRenderV2.PortalLightType.Player));
					}
				}
				Vector3 position = gameObject.transform.position;
				NativePortalScene nativeScene = MonoSingleton<PortalManagerV2>.Instance.Scene.nativeScene;
				ReadOnlySpan<NativePortal> readOnlySpan = nativeScene.renderPortals.AsArray().AsReadOnlySpan();
				for (int k = this.tempPortalLights.Count - 1; k >= 0; k--)
				{
					ValueTuple<Light, PortalRenderV2.PortalLightType> valueTuple = this.tempPortalLights[k];
					Light item2 = valueTuple.Item1;
					Vector3 vector = (valueTuple.Item2 == PortalRenderV2.PortalLightType.Player) ? position : item2.transform.position;
					float3 point = *Unsafe.As<Vector3, float3>(ref vector);
					Vector3 position2 = item2.transform.position;
					float range = item2.range;
					for (int l = 0; l < readOnlySpan.Length; l++)
					{
						NativePortal nativePortal = *readOnlySpan[l];
						PortalHandle handle = nativePortal.handle;
						Unity.Mathematics.Geometry.Plane plane = nativePortal.plane;
						float num = plane.SignedDistanceToPoint(point);
						if (num <= 0f && MathF.Abs(num) <= range)
						{
							Vector3 vector2 = nativePortal.transform.toLocalManaged.MultiplyPoint3x4(position2);
							float num2 = nativePortal.dimensions.x * 0.5f;
							float num3 = nativePortal.dimensions.y * 0.5f;
							Vector2 a2 = new Vector2(vector2.x, vector2.y);
							Vector2 b2 = new Vector2(Math.Clamp(vector2.x, -num2, num2), Math.Clamp(vector2.y, -num3, num3));
							float sqrMagnitude = (a2 - b2).sqrMagnitude;
							float num4 = range * range - num * num;
							if (sqrMagnitude <= num4)
							{
								int num5 = (handle.side == PortalSide.Enter) ? 1 : -1;
								if (nativePortal.renderData.mirror)
								{
									num5 = 0;
								}
								Unity.Mathematics.Geometry.Plane plane2 = readOnlySpan[l + num5]->plane;
								this.portalLights.Add(new ValueTuple<Light, PortalRenderV2.PortalLightType, Matrix4x4, Vector4>(item2, valueTuple.Item2, nativePortal.travelMatrixManaged, plane2.NormalAndDistance));
							}
						}
					}
				}
				while (this.portalLights.Count > this.globalPortalLightPositions.Length)
				{
					this.portalLights.RemoveAt(this.portalLights.Count - 1);
				}
				this.portalLightCount = Mathf.Min(this.portalLights.Count, this.globalPortalLightPositions.Length);
				Shader.SetGlobalFloat("_PortalLightCount", (float)this.portalLightCount);
				for (int m = 0; m < this.portalLightCount; m++)
				{
					ValueTuple<Light, PortalRenderV2.PortalLightType, Matrix4x4, Vector4> valueTuple2 = this.portalLights[m];
					Light item3 = this.portalLights[m].Item1;
					Transform transform = item3.transform;
					this.globalPortalLightPositions[m] = valueTuple2.Item3.MultiplyPoint3x4(transform.position);
					this.globalPortalLightDirs[m] = valueTuple2.Item3.MultiplyVector(-transform.forward);
					this.globalPortalLightColors[m] = item3.color * item3.intensity;
					bool flag = item3.type == LightType.Spot;
					float num6 = item3.spotAngle * 0.017453292f;
					float x = flag ? Mathf.Cos(num6 / 2f) : -1f;
					float y = flag ? (1f / (Mathf.Cos(num6 / 4f) - Mathf.Cos(num6 / 2f))) : 1f;
					float range2 = item3.range;
					this.globalPortalLightAttens[m] = new Vector4(x, y, range2, 0f);
					this.globalPortalLightPlanes[m] = valueTuple2.Item4;
				}
				Shader.SetGlobalVectorArray("_PortalLightPositions", this.globalPortalLightPositions);
				Shader.SetGlobalVectorArray("_PortalLightDirs", this.globalPortalLightDirs);
				Shader.SetGlobalVectorArray("_PortalLightColors", this.globalPortalLightColors);
				Shader.SetGlobalVectorArray("_PortalLightAttens", this.globalPortalLightAttens);
				Shader.SetGlobalVectorArray("_PortalLightPlanes", this.globalPortalLightPlanes);
			}
		}

		// Token: 0x06002A82 RID: 10882 RVA: 0x0013C7A6 File Offset: 0x0013A9A6
		[BurstCompile(CompileSynchronously = true, DisableSafetyChecks = true)]
		private unsafe static void RebuildMesh(NativePortal* portalsSpan, in int spanLength, SubMeshDescriptor* subMeshes, ref Mesh.MeshData data)
		{
			PortalRenderV2.RebuildMesh_00002A09$BurstDirectCall.Invoke(portalsSpan, spanLength, subMeshes, ref data);
		}

		// Token: 0x06002A83 RID: 10883 RVA: 0x0013C7B4 File Offset: 0x0013A9B4
		[BurstCompile(CompileSynchronously = true, DisableSafetyChecks = true)]
		private unsafe static void BurstRenderData(in NativePortalScene nativeScene, int mainCullingMask, in FogData defaultFogData, float maxDistance, float farClipPlane, int screenArea, float minPortalPixelArea, bool doOcclusionPass, in float4x4 defaultProjGPU, in float4x4 defaultProj, in float4x4 mirrorMatrix, ref NativeList<PortalRenderV2.PortalView> portalViewStack, ref NativeList<PortalRenderV2.PrepassData> prepass, ref NativeList<PortalRenderV2.OnscreenPortalData> onscreenPortalData, ref NativeList<float4x4> cullingFrusta, ref NativeHashMap<int, ushort> textureStoreMap, float3* clipBufferA, float3* clipBufferB, float4* frustumPlanes, ref NativeList<PortalRenderV2.RenderData> portalRenders)
		{
			PortalRenderV2.BurstRenderData_00002A0A$BurstDirectCall.Invoke(nativeScene, mainCullingMask, defaultFogData, maxDistance, farClipPlane, screenArea, minPortalPixelArea, doOcclusionPass, defaultProjGPU, defaultProj, mirrorMatrix, ref portalViewStack, ref prepass, ref onscreenPortalData, ref cullingFrusta, ref textureStoreMap, clipBufferA, clipBufferB, frustumPlanes, ref portalRenders);
		}

		// Token: 0x06002A84 RID: 10884 RVA: 0x0013C7EA File Offset: 0x0013A9EA
		[BurstCompile(CompileSynchronously = true, DisableSafetyChecks = true)]
		public static void SortPortals(ref NativeArray<PortalRenderV2.OnscreenPortalData> data, ref NativeArray<int> indices)
		{
			PortalRenderV2.SortPortals_00002A0B$BurstDirectCall.Invoke(ref data, ref indices);
		}

		// Token: 0x06002A85 RID: 10885 RVA: 0x0013C7F4 File Offset: 0x0013A9F4
		public static void DebugFrustum(Matrix4x4 viewM, Matrix4x4 projM, Color color)
		{
			Matrix4x4 inverse = (projM * viewM).inverse;
			Vector3[] array = new Vector3[]
			{
				new Vector3(-1f, -1f, -1f),
				new Vector3(1f, -1f, -1f),
				new Vector3(1f, 1f, -1f),
				new Vector3(-1f, 1f, -1f),
				new Vector3(-1f, -1f, 1f),
				new Vector3(1f, -1f, 1f),
				new Vector3(1f, 1f, 1f),
				new Vector3(-1f, 1f, 1f)
			};
			Vector3[] array2 = new Vector3[8];
			for (int i = 0; i < 8; i++)
			{
				Vector4 vector = new Vector4(array[i].x, array[i].y, array[i].z, 1f);
				vector = inverse * vector;
				array2[i] = new Vector3(vector.x / vector.w, vector.y / vector.w, vector.z / vector.w);
			}
			float duration = 0.01f;
			Debug.DrawLine(array2[0], array2[1], color, duration);
			Debug.DrawLine(array2[1], array2[2], color, duration);
			Debug.DrawLine(array2[2], array2[3], color, duration);
			Debug.DrawLine(array2[3], array2[0], color, duration);
			Debug.DrawLine(array2[4], array2[5], color, duration);
			Debug.DrawLine(array2[5], array2[6], color, duration);
			Debug.DrawLine(array2[6], array2[7], color, duration);
			Debug.DrawLine(array2[7], array2[4], color, duration);
			Debug.DrawLine(array2[0], array2[4], color, duration);
			Debug.DrawLine(array2[1], array2[5], color, duration);
			Debug.DrawLine(array2[2], array2[6], color, duration);
			Debug.DrawLine(array2[3], array2[7], color, duration);
		}

		// Token: 0x06002A86 RID: 10886 RVA: 0x0013CA90 File Offset: 0x0013AC90
		[BurstCompile(CompileSynchronously = true, DisableSafetyChecks = true)]
		public unsafe static void ExtractFrustumPlanes(float4x4* matrix, float4* planes)
		{
			PortalRenderV2.ExtractFrustumPlanes_00002A0D$BurstDirectCall.Invoke(matrix, planes);
		}

		// Token: 0x06002A87 RID: 10887 RVA: 0x0013CA9C File Offset: 0x0013AC9C
		[BurstCompile(CompileSynchronously = true, DisableSafetyChecks = true)]
		private unsafe static ushort GetOnscreenPortalsBurst(in NativePortalScene scene, float3* enterPos, in float4x4 enterViewM, float4x4* enterCullM, float maxDistance, float farClipPlane, int ignoreIndex, int depth, int parentOnscreenIndex, float4* frustumPlanes, float3* clipBufferA, float3* clipBufferB, int screenArea, float minPortalPixelArea, in float4x4 defaultProjectionMatrix, ref NativeList<float4x4> cullingFrusta, ref NativeList<PortalRenderV2.OnscreenPortalData> onscreenPortalData)
		{
			return PortalRenderV2.GetOnscreenPortalsBurst_00002A0E$BurstDirectCall.Invoke(scene, enterPos, enterViewM, enterCullM, maxDistance, farClipPlane, ignoreIndex, depth, parentOnscreenIndex, frustumPlanes, clipBufferA, clipBufferB, screenArea, minPortalPixelArea, defaultProjectionMatrix, ref cullingFrusta, ref onscreenPortalData);
		}

		// Token: 0x06002A88 RID: 10888 RVA: 0x0013CACC File Offset: 0x0013ACCC
		private static float4x4 Frustum(float l, float r, float b, float t, float n, float f)
		{
			float num = 1f / (r - l);
			float num2 = 1f / (t - b);
			float num3 = 1f / (n - f);
			return new float4x4(new float4(2f * n * num, 0f, 0f, 0f), new float4(0f, 2f * n * num2, 0f, 0f), new float4((r + l) * num, (t + b) * num2, (f + n) * num3, -1f), new float4(0f, 0f, 2f * f * n * num3, 0f));
		}

		// Token: 0x06002A89 RID: 10889 RVA: 0x0013CB76 File Offset: 0x0013AD76
		[BurstCompile(CompileSynchronously = true, DisableSafetyChecks = true)]
		public unsafe static bool CalculateCullingData(float3* clippedVerts, int count, in float4x4 enterViewM, in float4x4 proj, int screenArea, float areaThreshold, out float4 rectBounds, out float nearClip)
		{
			return PortalRenderV2.CalculateCullingData_00002A10$BurstDirectCall.Invoke(clippedVerts, count, enterViewM, proj, screenArea, areaThreshold, out rectBounds, out nearClip);
		}

		// Token: 0x06002A8A RID: 10890 RVA: 0x0013CB8C File Offset: 0x0013AD8C
		private void DebugRect(float minX, float maxX, float minY, float maxY, float nearClip, Matrix4x4 enterViewMatrix)
		{
			Vector3 vector = new Vector3(minX, maxY, nearClip);
			Vector3 vector2 = new Vector3(maxX, maxY, nearClip);
			Vector3 vector3 = new Vector3(minX, minY, nearClip);
			Vector3 vector4 = new Vector3(maxX, minY, nearClip);
			Matrix4x4 inverse = enterViewMatrix.inverse;
			vector = inverse.MultiplyPoint3x4(vector);
			vector2 = inverse.MultiplyPoint3x4(vector2);
			vector3 = inverse.MultiplyPoint3x4(vector3);
			vector4 = inverse.MultiplyPoint3x4(vector4);
			Debug.DrawLine(vector, vector2, Color.red, 0.01f);
			Debug.DrawLine(vector2, vector4, Color.red, 0.01f);
			Debug.DrawLine(vector4, vector3, Color.red, 0.01f);
			Debug.DrawLine(vector3, vector, Color.red, 0.01f);
		}

		// Token: 0x06002A8B RID: 10891 RVA: 0x0013CC38 File Offset: 0x0013AE38
		private void DestroyTextures()
		{
			PostProcessV2_Handler.TryDestroyTexture(this.portalOcclusionData, true);
			PostProcessV2_Handler.TryDestroyTexture(this.portalCompositeColor, true);
			PostProcessV2_Handler.TryDestroyTexture(this.portalCompositeDepth, true);
			PostProcessV2_Handler.TryDestroyTexture(this.portalCompositeOutlineData, true);
			if (this.portalCompositeOcclusionData != null)
			{
				for (int i = 0; i < this.portalCompositeOcclusionData.Length; i++)
				{
					PostProcessV2_Handler.TryDestroyTexture(this.portalCompositeOcclusionData[i], true);
				}
			}
		}

		// Token: 0x06002A8C RID: 10892 RVA: 0x0013CCA0 File Offset: 0x0013AEA0
		public void Initialize(bool forceInit = false)
		{
			if (this.portalCam == null)
			{
				return;
			}
			RenderTexture mainTex = this.pph.mainTex;
			if (mainTex == null)
			{
				return;
			}
			int width = mainTex.width;
			int height = mainTex.height;
			if (!forceInit)
			{
				if (width == this.lastWidth && height == this.lastHeight)
				{
					return;
				}
				this.DestroyTextures();
				this.lastWidth = width;
				this.lastHeight = height;
				this.screenArea = width * height;
			}
			this.lastWidth = width;
			this.lastHeight = height;
			this.screenArea = width * height;
			if (this.portalOcclusionData == null)
			{
				this.portalOcclusionData = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB64, RenderTextureReadWrite.Linear)
				{
					name = "Portal Occlusion Data",
					antiAliasing = 1,
					filterMode = FilterMode.Point
				};
				this.portalOcclusionDataIdentifier = new RenderTargetIdentifier(this.portalOcclusionData);
			}
			if (this.portalCompositeIdentifiers == null || this.portalCompositeIdentifiers.Length != 2)
			{
				this.portalCompositeIdentifiers = new RenderTargetIdentifier[2];
			}
			if (this.portalCompositeColor == null)
			{
				this.portalCompositeColor = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32)
				{
					name = "Portal Composite Color",
					antiAliasing = 1,
					filterMode = FilterMode.Point
				};
				this.portalCompositeIdentifiers[0] = new RenderTargetIdentifier(this.portalCompositeColor);
				this.portalCompositeOutlineData = new RenderTexture(width, height, 0, RenderTextureFormat.RG16)
				{
					name = "Portal Composite Outline Data",
					antiAliasing = 1,
					filterMode = FilterMode.Point
				};
				this.portalCompositeIdentifiers[1] = new RenderTargetIdentifier(this.portalCompositeOutlineData);
			}
			if (this.portalCompositeDepth == null)
			{
				this.portalCompositeDepth = new RenderTexture(width, height, 32, RenderTextureFormat.Depth)
				{
					name = "Portal Composite Depth",
					antiAliasing = 1,
					filterMode = FilterMode.Point
				};
				this.portalCompositeDepthIdentifier = new RenderTargetIdentifier(this.portalCompositeDepth);
			}
			this.bitsetMaxMip = Mathf.FloorToInt(Mathf.Log((float)Mathf.Max(width, height), 2f));
			int num = Mathf.Max(1, this.bitsetMaxMip + 1);
			this.portalCompositeOcclusionData = new RenderTexture[num];
			this.portalCompositeOcclusionDataIdentifiers = new RenderTargetIdentifier[this.portalCompositeOcclusionData.Length];
			int num2 = width;
			int num3 = height;
			for (int i = 0; i < num; i++)
			{
				RenderTexture renderTexture = new RenderTexture(num2, num3, 0, RenderTextureFormat.ARGB64, RenderTextureReadWrite.Linear)
				{
					name = string.Format("Portal Composite Occlusion Data Mip {0}", i),
					antiAliasing = 1,
					filterMode = FilterMode.Point
				};
				renderTexture.Create();
				this.portalCompositeOcclusionData[i] = renderTexture;
				this.portalCompositeOcclusionDataIdentifiers[i] = new RenderTargetIdentifier(renderTexture);
				num2 /= 2;
				num3 /= 2;
				num2 = ((num2 > 0) ? num2 : 1);
				num3 = ((num3 > 0) ? num3 : 1);
			}
			PostProcessV2_Handler instance = MonoSingleton<PostProcessV2_Handler>.Instance;
			instance.buffers[0] = instance.mainTex.colorBuffer;
			instance.buffers[1] = instance.reusableBufferA.colorBuffer;
			instance.buffers[2] = instance.viewNormal.colorBuffer;
			this.portalCam.SetTargetBuffers(instance.buffers, instance.depthBuffer.depthBuffer);
			if (Application.isPlaying)
			{
				if (this.bloodOilCB == null)
				{
					this.bloodOilCB = new CommandBuffer();
					this.bloodOilCB.name = "Portal Blood and Oil";
				}
				this.bloodOilCB.Clear();
				this.bloodOilCB.SetGlobalTexture("_WorldNormal", this.pph.viewNormal.colorBuffer);
				this.bloodOilCB.SetGlobalTexture("_BloodstainTex", this.pph.reusableBufferB.colorBuffer);
				this.bloodOilCB.SetGlobalTexture("_OilStainTex", this.pph.reusableBufferB.colorBuffer);
				Graphics.ExecuteCommandBuffer(this.bloodOilCB);
			}
			if (this.mainPortalDraw == null)
			{
				this.mainPortalDraw = new CommandBuffer();
				this.mainPortalDraw.name = "Portal Draw";
				this.mainPortalDraw.DrawMesh(this.totalPortalMesh, Matrix4x4.identity, this.portalMaterial, 0, 0);
			}
			this.mainCam.RemoveCommandBuffer(CameraEvent.BeforeForwardOpaque, this.mainPortalDraw);
			this.mainCam.AddCommandBuffer(CameraEvent.BeforeForwardOpaque, this.mainPortalDraw);
			if (this.cb == null)
			{
				this.cb = new CommandBuffer();
				this.cb.name = "Portal";
			}
		}

		// Token: 0x06002A8D RID: 10893 RVA: 0x0013D0FC File Offset: 0x0013B2FC
		private Matrix4x4 MakeProjectionMatrixFlippedZ(Matrix4x4 proj)
		{
			ref Matrix4x4 ptr = ref proj;
			ptr[2, 0] = ptr[2, 0] * -1f;
			ptr = ref proj;
			ptr[2, 1] = ptr[2, 1] * -1f;
			ptr = ref proj;
			ptr[2, 2] = ptr[2, 2] * -1f;
			ptr = ref proj;
			ptr[2, 3] = ptr[2, 3] * -1f;
			return proj;
		}

		// Token: 0x06002A8E RID: 10894 RVA: 0x0013D170 File Offset: 0x0013B370
		private unsafe void DepthPrepass()
		{
			RenderBuffer colorBuffer;
			RenderBuffer depthBuffer;
			if (Application.isPlaying)
			{
				colorBuffer = this.pph.mainTex.colorBuffer;
				depthBuffer = this.pph.depthBuffer.depthBuffer;
			}
			else
			{
				if (this.mainCam == null || this.mainCam.activeTexture == null)
				{
					return;
				}
				colorBuffer = this.mainCam.activeTexture.colorBuffer;
				depthBuffer = this.mainCam.activeTexture.depthBuffer;
			}
			colorBuffer.GetNativeRenderBufferPtr();
			depthBuffer.GetNativeRenderBufferPtr();
			if (this.cb == null)
			{
				this.cb = new CommandBuffer();
				this.cb.name = "Portal Depth Prepass";
			}
			else
			{
				this.cb.Clear();
			}
			Color fogColor = RenderSettings.fogColor;
			this.cb.SetRenderTarget(this.portalCompositeIdentifiers[0], this.portalCompositeDepthIdentifier);
			this.cb.ClearRenderTarget(true, true, Color.clear);
			PostProcessV2_Handler instance = MonoSingleton<PostProcessV2_Handler>.Instance;
			this.cb.SetRenderTarget(instance.mainTex, instance.depthBuffer.depthBuffer);
			this.cb.ClearRenderTarget(true, true, fogColor);
			this.cb.SetRenderTarget(this.portalOcclusionDataIdentifier);
			this.cb.ClearRenderTarget(false, true, Color.clear);
			RenderTargetIdentifier renderTargetIdentifier = this.portalCompositeOcclusionDataIdentifiers[0];
			this.cb.SetRenderTarget(renderTargetIdentifier);
			this.cb.ClearRenderTarget(false, true, Color.clear);
			this.cb.SetGlobalTexture(this.portalDepthID, instance.depthBuffer.depthBuffer);
			this.cb.SetGlobalTexture(this.portalOcclusionDataID, this.portalOcclusionDataIdentifier);
			this.cb.SetGlobalTexture(this.portalCompositeColorID, this.portalCompositeIdentifiers[0]);
			this.cb.SetGlobalTexture(this.portalCompositeOutlineDatahID, this.portalCompositeIdentifiers[1]);
			this.cb.SetGlobalTexture(this.portalCompositeOcclusionDataID, renderTargetIdentifier);
			int length = this.prepassPortals.Length;
			PortalRenderV2.PrepassData* unsafeReadOnlyPtr = this.prepassPortals.GetUnsafeReadOnlyPtr<PortalRenderV2.PrepassData>();
			PortalRenderV2.OnscreenPortalData* unsafeReadOnlyPtr2 = this.onscreenPortalData.GetUnsafeReadOnlyPtr<PortalRenderV2.OnscreenPortalData>();
			for (int i = 0; i < length; i++)
			{
				ref PortalRenderV2.PrepassData ptr = ref unsafeReadOnlyPtr[i];
				ref Matrix4x4 ptr2 = ref Unsafe.As<float4x4, Matrix4x4>(ref ptr.viewMatrix);
				ref Vector4 ptr3 = ref Unsafe.As<float4, Vector4>(ref ptr.clipPlane);
				this.cb.SetGlobalVector(this.portalClipPlaneID, ptr3);
				if (ptr.handleIndex == -3)
				{
					if (ptr.parentHandleIndex == 65535)
					{
						this.cb.SetRenderTarget(renderTargetIdentifier, this.portalCompositeDepthIdentifier);
					}
					else
					{
						this.cb.SetRenderTarget(this.portalOcclusionDataIdentifier, instance.depthBuffer.depthBuffer);
					}
				}
				if (ptr.handleIndex > -1)
				{
					if (ptr.inMirroredSpace)
					{
						this.cb.SetInvertCulling(true);
						this.cb.SetViewProjectionMatrices(ptr2, this.defaultProjectionMatrixMirrored);
					}
					else
					{
						this.cb.SetViewProjectionMatrices(ptr2, this.defaultProjectionMatrix);
					}
					int depthSortedIndex = unsafeReadOnlyPtr2[ptr.onscreenIndex].depthSortedIndex;
					Vector4 value = (depthSortedIndex >= 64) ? Vector4.zero : PortalRenderV2.IndexToBitMask(depthSortedIndex);
					this.cb.SetGlobalVector(this.portalDrawBitID, value);
					this.cb.DrawMesh(this.totalPortalMesh, PortalRenderV2.identityMatrix, this.portalCompositeMaterial, ptr.handleIndex + 1, 0);
					this.cb.SetInvertCulling(false);
				}
				if (ptr.handleIndex == -2)
				{
					if (ptr.inMirroredSpace)
					{
						this.cb.SetInvertCulling(true);
						this.cb.SetViewProjectionMatrices(ptr2, this.defaultProjectionMatrixMirrored);
					}
					else
					{
						this.cb.SetViewProjectionMatrices(ptr2, this.defaultProjectionMatrix);
					}
					this.cb.DrawMesh(this.occluderMesh, PortalRenderV2.identityMatrix, this.portalCompositeMaterial, 0, 1);
					this.cb.SetInvertCulling(false);
				}
				if (ptr.handleIndex == -1 && ptr.parentHandleIndex != 65535)
				{
					this.cb.SetRenderTarget(renderTargetIdentifier, this.portalCompositeDepthIdentifier);
					this.cb.ClearRenderTarget(RTClearFlags.Stencil, Color.clear, 0f, 0U);
					if (this.scene.nativeScene.renderPortals[(int)ptr.parentHandleIndex].renderData.mirror ^ ptr.inMirroredSpace)
					{
						this.cb.SetInvertCulling(true);
						this.cb.SetViewProjectionMatrices(ptr2, this.defaultProjectionMatrixMirrored);
					}
					else
					{
						this.cb.SetViewProjectionMatrices(ptr2, this.defaultProjectionMatrix);
					}
					this.cb.SetGlobalFloat(this.InMirroredSpaceID, ptr.inMirroredSpace ? 1f : 0f);
					int submeshIndex = (int)(ptr.parentHandleIndex + 1);
					this.cb.DrawMesh(this.totalPortalMesh, PortalRenderV2.identityMatrix, this.portalCompositeMaterial, submeshIndex, 2);
					this.cb.DrawMesh(this.totalPortalMesh, PortalRenderV2.identityMatrix, this.portalCompositeMaterial, submeshIndex, 3);
					this.cb.SetInvertCulling(false);
					this.cb.SetRenderTarget(this.portalOcclusionDataIdentifier, instance.depthBuffer.depthBuffer);
					this.cb.ClearRenderTarget(true, false, Color.clear);
				}
			}
			if (this.doOcclusionPass)
			{
				for (int j = 0; j < this.bitsetMaxMip; j++)
				{
					this.cb.SetGlobalTexture(this.portalOcclusionDataID, this.portalCompositeOcclusionDataIdentifiers[j]);
					this.cb.SetRenderTarget(this.portalCompositeOcclusionDataIdentifiers[j + 1]);
					this.cb.DrawProcedural(PortalRenderV2.identityMatrix, this.portalBitset64DownsampleMat, 0, MeshTopology.Triangles, 3, 1);
				}
			}
			Graphics.ExecuteCommandBuffer(this.cb);
			if (this.doOcclusionPass)
			{
				this.occlusionReadback = AsyncGPUReadback.Request(this.portalCompositeOcclusionData[this.bitsetMaxMip], 0, new Action<AsyncGPUReadbackRequest>(PortalRenderV2.OnOcclusionReadbackCompleted));
			}
			GL.Flush();
		}

		// Token: 0x06002A8F RID: 10895 RVA: 0x0013D794 File Offset: 0x0013B994
		private static void OnOcclusionReadbackCompleted(AsyncGPUReadbackRequest request)
		{
			MonoSingleton<PortalManagerV2>.Instance.render.occlusionBitset = request.GetData<ulong>(0)[0];
		}

		// Token: 0x06002A90 RID: 10896 RVA: 0x0013D7C4 File Offset: 0x0013B9C4
		private static Vector4 IndexToBitMask(int index)
		{
			int num = index % 16;
			int num2 = 1 << num;
			Vector4 zero = Vector4.zero;
			if (index < 16)
			{
				zero.x = (float)num2;
			}
			else if (index < 32)
			{
				zero.y = (float)num2;
			}
			else if (index < 48)
			{
				zero.z = (float)num2;
			}
			else
			{
				zero.w = (float)num2;
			}
			return zero / 65535f;
		}

		// Token: 0x06002A91 RID: 10897 RVA: 0x0013D827 File Offset: 0x0013BA27
		[BurstCompile(CompileSynchronously = true, DisableSafetyChecks = true)]
		public static void UpdateOcclusionBurst([NoAlias] ref NativeList<PortalRenderV2.OnscreenPortalData> data, ulong bitset, [NoAlias] ref NativeArray<bool> visibility)
		{
			PortalRenderV2.UpdateOcclusionBurst_00002A18$BurstDirectCall.Invoke(ref data, bitset, ref visibility);
		}

		// Token: 0x06002A92 RID: 10898 RVA: 0x0013D834 File Offset: 0x0013BA34
		public unsafe void Render(Camera cam)
		{
			this.mainCam = cam;
			this.UpdatePortalLights();
			RenderBuffer colorBuffer;
			RenderBuffer depthBuffer;
			if (Application.isPlaying)
			{
				colorBuffer = this.pph.mainTex.colorBuffer;
				depthBuffer = this.pph.depthBuffer.depthBuffer;
			}
			else
			{
				if (this.mainCam == null || this.mainCam.activeTexture == null)
				{
					return;
				}
				colorBuffer = this.mainCam.targetTexture.colorBuffer;
				depthBuffer = this.mainCam.targetTexture.depthBuffer;
			}
			colorBuffer.GetNativeRenderBufferPtr();
			depthBuffer.GetNativeRenderBufferPtr();
			int length = this.renderDatas.Length;
			Matrix4x4 identity = Matrix4x4.identity;
			BloodsplatterManager instance = MonoSingleton<BloodsplatterManager>.Instance;
			StainVoxelManager instance2 = MonoSingleton<StainVoxelManager>.Instance;
			PostProcessV2_Handler instance3 = MonoSingleton<PostProcessV2_Handler>.Instance;
			bool fog = RenderSettings.fog;
			Color fogColor = RenderSettings.fogColor;
			float fogStartDistance = RenderSettings.fogStartDistance;
			float fogEndDistance = RenderSettings.fogEndDistance;
			if (this.doOcclusionPass)
			{
				if (!this.occlusionReadback.done)
				{
					this.occlusionReadback.WaitForCompletion();
				}
				PortalRenderV2.UpdateOcclusionBurst(ref this.onscreenPortalData, MonoSingleton<PortalManagerV2>.Instance.render.occlusionBitset, ref this.portalVisibility);
			}
			if (this.scene == null || !this.scene.nativeScene.valid || !this.scene.nativeScene.renderPortals.IsCreated || this.scene.nativeScene.renderPortals.Length == 0)
			{
				return;
			}
			PortalRenderV2.RenderData* unsafeReadOnlyPtr = this.renderDatas.GetUnsafeReadOnlyPtr<PortalRenderV2.RenderData>();
			NativePortal* unsafeReadOnlyPtr2 = this.scene.nativeScene.renderPortals.GetUnsafeReadOnlyPtr<NativePortal>();
			int length2 = this.scene.nativeScene.renderPortals.Length;
			this.portalCam.projectionMatrix = this.defaultProjectionMatrix;
			if (this.recursionPortalDraw == null)
			{
				this.recursionPortalDraw = new CommandBuffer();
				this.recursionPortalDraw.name = "Recursion Portal Draw";
			}
			for (int i = length - 1; i >= 0; i--)
			{
				PortalRenderV2.RenderData renderData = unsafeReadOnlyPtr[i];
				if (!this.doOcclusionPass || this.portalVisibility[(int)renderData.onscreenIndex])
				{
					Vector4 value = *Unsafe.As<float4, Vector4>(ref renderData.clipPlane);
					Shader.SetGlobalVector(this.portalClipPlaneID, value);
					PortalRenderV2.OnscreenPortalData onscreenPortalData = this.onscreenPortalData[(int)renderData.onscreenIndex];
					this.portalCam.transform.SetPositionAndRotation(renderData.viewPos, renderData.viewRot);
					this.portalCam.nearClipPlane = onscreenPortalData.nearClip;
					this.portalCam.cullingMatrix = renderData.cullingMatrix;
					this.portalCam.SetTargetBuffers(instance3.buffers, instance3.depthBuffer.depthBuffer);
					int handleIndex = (int)renderData.handleIndex;
					NativePortal nativePortal = unsafeReadOnlyPtr2[renderData.handleIndex];
					Portal portalObject = this.scene.GetPortalObject(nativePortal.handle);
					this.portalCam.RemoveCommandBuffer(CameraEvent.BeforeForwardOpaque, this.recursionPortalDraw);
					this.recursionPortalDraw.Clear();
					this.recursionPortalDraw.SetGlobalFloat(this.InMirroredSpaceID, renderData.outMirroredSpace ? 1f : 0f);
					this.recursionPortalDraw.ClearRenderTarget(RTClearFlags.Depth, Color.clear, 0f, 0U);
					if (nativePortal.renderData.mirror)
					{
						this.recursionPortalDraw.SetViewProjectionMatrices(renderData.enterViewMatrix, this.defaultProjectionMatrixMirrored);
					}
					else
					{
						this.recursionPortalDraw.SetViewProjectionMatrices(renderData.enterViewMatrix, this.defaultProjectionMatrix);
					}
					int depthSortedIndex = onscreenPortalData.depthSortedIndex;
					this.recursionPortalDraw.SetGlobalFloat(this.skipOcclusionDiscardID, (depthSortedIndex >= 64) ? 1f : 0f);
					this.recursionPortalDraw.SetGlobalVector(this.portalDrawBitID, PortalRenderV2.IndexToBitMask(depthSortedIndex));
					this.recursionPortalDraw.DrawMesh(this.totalPortalMesh, identity, this.portalCompositeMaterial, handleIndex + 1, 4);
					int num = (nativePortal.handle.side == PortalSide.Enter) ? 1 : -1;
					if (nativePortal.renderData.mirror)
					{
						num = 0;
					}
					Unity.Mathematics.Geometry.Plane plane = unsafeReadOnlyPtr2[(int)renderData.handleIndex + num].plane;
					this.recursionPortalDraw.SetGlobalVector(this.portalCamForwardID, this.portalCam.transform.forward);
					this.recursionPortalDraw.SetViewProjectionMatrices(this.portalCam.worldToCameraMatrix, this.defaultProjectionMatrix);
					for (int j = 0; j < length2; j++)
					{
						if (renderData.canSeeItself || j != handleIndex)
						{
							NativePortal nativePortal2 = unsafeReadOnlyPtr2[j];
							if ((!nativePortal2.renderData.mirror || nativePortal2.handle.side != PortalSide.Exit) && (nativePortal2.renderData.renderSettings != PortalSideFlags.Exit || nativePortal2.handle.side != PortalSide.Enter) && (nativePortal2.renderData.renderSettings != PortalSideFlags.Enter || nativePortal2.handle.side != PortalSide.Exit) && nativePortal2.renderData.renderSettings != PortalSideFlags.None)
							{
								float3 center = nativePortal2.transform.center;
								if (Vector3.Dot(plane.Normal, center) + plane.Distance <= 0f)
								{
									Unity.Mathematics.Geometry.Plane plane2 = nativePortal2.plane;
									float num2 = MathF.Abs(Vector3.Dot(plane.Normal, plane2.Normal));
									float num3 = Mathf.Abs(MathF.Abs(plane2.Distance) - MathF.Abs(plane.Distance));
									if (num2 < -0.99f || num3 >= 0.01f)
									{
										if (renderData.depth >= renderData.maxDepth && nativePortal2.renderData.supportsInfiniteRecursion)
										{
											Portal portal = Resources.InstanceIDToObject(nativePortal2.handle.instanceId) as Portal;
											this.recursionPortalDraw.SetGlobalTexture("_FallbackTex", (nativePortal2.handle.side == PortalSide.Enter) ? portal.fakeEnterTex : portal.fakeExitTex);
											this.recursionPortalDraw.SetGlobalMatrix("_FallbackViewMatrix", portal.fakeVPMatrix);
											this.recursionPortalDraw.DrawMesh(this.totalPortalMesh, identity, this.portalMaterial, j + 1, 1);
										}
										else
										{
											this.recursionPortalDraw.DrawMesh(this.totalPortalMesh, identity, this.portalMaterial, j + 1, 0);
										}
									}
								}
							}
						}
					}
					this.portalCam.AddCommandBuffer(CameraEvent.BeforeForwardOpaque, this.recursionPortalDraw);
					this.portalCam.RemoveCommandBuffers(CameraEvent.BeforeForwardAlpha);
					this.bloodOilCB.Clear();
					Matrix4x4 inverseVP_NonOblique = MonoSingleton<PostProcessV2_Handler>.Instance.GetInverseVP_NonOblique(this.portalCam);
					this.bloodOilCB.SetGlobalMatrix("_InverseVP", inverseVP_NonOblique);
					this.bloodOilCB.SetGlobalVector("_ProjectionParams_Oblique", PostProcessV2_Handler.GetProjectionParams(this.portalCam));
					this.bloodOilCB.SetGlobalMatrix("_InvProjection_Oblique", this.portalCam.projectionMatrix.inverse);
					this.bloodOilCB.SetGlobalMatrix("_InverseView", this.portalCam.cameraToWorldMatrix);
					this.bloodOilCB.SetGlobalTexture("_DepthBuffer", instance3.depthBuffer);
					this.bloodOilCB.SetGlobalInteger("_FixOblique", 1);
					this.bloodOilCB.SetRenderTarget(this.pph.reusableBufferB.colorBuffer);
					this.bloodOilCB.ClearRenderTarget(false, true, Color.clear);
					this.bloodOilCB.SetViewProjectionMatrices(this.portalCam.worldToCameraMatrix, this.portalCam.projectionMatrix);
					if (instance.usedComputeShadersAtStart)
					{
						this.bloodOilCB.DrawMeshInstancedIndirect(instance.optimizedBloodMesh, 0, instance.stainMat, 0, instance.argsBuffer, 0, null);
					}
					else
					{
						this.bloodOilCB.DrawMesh(instance.totalStainMesh, identity, instance.stainMat);
					}
					this.bloodOilCB.SetRenderTarget(instance3.mainTex.colorBuffer);
					if (nativePortal.renderData.mirror)
					{
						this.bloodOilCB.SetViewProjectionMatrices(renderData.enterViewMatrix, this.defaultProjectionMatrixMirrored);
					}
					else
					{
						this.bloodOilCB.SetViewProjectionMatrices(renderData.enterViewMatrix, this.mainCam.projectionMatrix);
					}
					this.bloodOilCB.DrawMesh(this.totalPortalMesh, identity, instance.bloodCompositeMaterial, handleIndex + 1, 0);
					this.bloodOilCB.SetRenderTarget(this.pph.reusableBufferB.colorBuffer);
					this.bloodOilCB.ClearRenderTarget(false, true, new Color(1f, 1f, 1f, 0f));
					this.bloodOilCB.SetViewProjectionMatrices(this.portalCam.worldToCameraMatrix, this.portalCam.projectionMatrix);
					if (instance.usedComputeShadersAtStart)
					{
						this.bloodOilCB.DrawMeshInstancedIndirect(instance2.gasStainMesh, 0, instance2.gasStainMat, 0, instance2.argsBuffer, 0, null);
					}
					this.bloodOilCB.SetRenderTarget(instance3.mainTex.colorBuffer);
					if (nativePortal.renderData.mirror)
					{
						this.bloodOilCB.SetViewProjectionMatrices(renderData.enterViewMatrix, this.defaultProjectionMatrixMirrored);
					}
					else
					{
						this.bloodOilCB.SetViewProjectionMatrices(renderData.enterViewMatrix, this.mainCam.projectionMatrix);
					}
					this.bloodOilCB.DrawMesh(this.totalPortalMesh, identity, instance2.gasolineCompositeMaterial, handleIndex + 1, 0);
					this.portalCam.AddCommandBuffer(CameraEvent.BeforeForwardAlpha, this.bloodOilCB);
					this.portalCam.cullingMask = renderData.cullingMask;
					Material skybox = RenderSettings.skybox;
					Material material = (nativePortal.handle.side == PortalSide.Enter) ? portalObject.overrideSkyboxEnter : portalObject.overrideSkyboxExit;
					if (material != null)
					{
						RenderSettings.skybox = material;
					}
					RenderSettings.fog = renderData.useFog;
					RenderSettings.fogColor = renderData.fogColor;
					RenderSettings.fogStartDistance = renderData.fogStart;
					RenderSettings.fogEndDistance = renderData.fogEnd;
					instance3.RenderSpaceSky(this.portalCam);
					if (portalObject.updateLimboSkybox)
					{
						instance3.RenderLimboSkyboxes(this.portalCam);
					}
					this.portalCam.Render();
					RenderSettings.skybox = skybox;
					RenderSettings.fog = (this.defaultFogData.useFog == 1);
					RenderSettings.fogColor = this.defaultFogData.fogColor;
					RenderSettings.fogStartDistance = this.defaultFogData.fogStart;
					RenderSettings.fogEndDistance = this.defaultFogData.fogEnd;
					this.cb.Clear();
					this.cb.name = "Portal Composite";
					this.cb.SetGlobalTexture("_PortalColor", instance3.mainTex.colorBuffer);
					this.cb.SetGlobalTexture("_PortalOutlineData", instance3.reusableBufferA);
					this.cb.SetRenderTarget(this.portalCompositeIdentifiers, this.portalCompositeDepthIdentifier);
					this.cb.SetGlobalFloat("_PortalDepthLerp", 0f);
					if (renderData.parentIndex != 65535)
					{
						this.cb.ClearRenderTarget(RTClearFlags.Stencil, Color.clear, 0f, 0U);
						if (renderData.inMirroredSpace)
						{
							this.cb.SetInvertCulling(true);
							this.cb.SetViewProjectionMatrices(renderData.enterViewMatrix, this.defaultProjectionMatrixMirrored);
						}
						else
						{
							this.cb.SetViewProjectionMatrices(renderData.enterViewMatrix, this.defaultProjectionMatrix);
						}
						this.cb.DrawMesh(this.totalPortalMesh, identity, this.portalCompositeMaterial, handleIndex + 1, 2);
						this.cb.SetInvertCulling(false);
						if (unsafeReadOnlyPtr2[renderData.parentIndex].renderData.mirror ^ renderData.inMirroredSpace)
						{
							this.cb.SetInvertCulling(true);
							this.cb.SetViewProjectionMatrices(renderData.parentViewMatrix, this.defaultProjectionMatrixMirrored);
						}
						else
						{
							this.cb.SetViewProjectionMatrices(renderData.parentViewMatrix, this.defaultProjectionMatrix);
						}
						this.cb.SetGlobalFloat(this.InMirroredSpaceID, renderData.outMirroredSpace ? 1f : 0f);
						this.cb.DrawMesh(this.totalPortalMesh, identity, this.portalCompositeMaterial, (int)(renderData.parentIndex + 1), 5);
						this.cb.SetInvertCulling(false);
						this.cb.SetGlobalFloat(this.InMirroredSpaceID, 0f);
					}
					else
					{
						this.cb.SetGlobalFloat(this.InMirroredSpaceID, renderData.outMirroredSpace ? 1f : 0f);
						this.cb.SetViewProjectionMatrices(renderData.enterViewMatrix, this.defaultProjectionMatrix);
						this.cb.DrawMesh(this.totalPortalMesh, identity, this.portalCompositeMaterial, handleIndex + 1, 6);
					}
					Graphics.ExecuteCommandBuffer(this.cb);
					Shader.SetGlobalFloat(this.InMirroredSpaceID, 0f);
					portalObject.TryStoreTexture((int)renderData.onscreenIndex, ref this.defaultProjectionMatrix, ref renderData.enterViewMatrix, this.portalCompositeColor, nativePortal.handle.side);
				}
			}
			this.tempPortalLights.Clear();
			this.portalLights.Clear();
		}

		// Token: 0x06002A93 RID: 10899 RVA: 0x0013E554 File Offset: 0x0013C754
		internal void SetPortalOcclusion(bool enabled)
		{
			this.doOcclusionPass = enabled;
		}

		// Token: 0x06002A94 RID: 10900 RVA: 0x00004B1B File Offset: 0x00002D1B
		internal void GetOcclusionResults()
		{
		}

		// Token: 0x06002A97 RID: 10903 RVA: 0x0013E708 File Offset: 0x0013C908
		[BurstCompile(CompileSynchronously = true, DisableSafetyChecks = true)]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static void RebuildMesh$BurstManaged(NativePortal* portalsSpan, in int spanLength, SubMeshDescriptor* subMeshes, ref Mesh.MeshData data)
		{
			NativeArray<PortalRenderV2.Vertex> vertexData = data.GetVertexData<PortalRenderV2.Vertex>(0);
			NativeArray<ushort> indexData = data.GetIndexData<ushort>();
			for (int i = 0; i < spanLength; i++)
			{
				ref NativePortal ptr = ref portalsSpan[i];
				int num = i * 4;
				int num2 = i * 6;
				bool flag = false;
				if (ptr.renderData.renderSettings == PortalSideFlags.Exit && ptr.handle.side == PortalSide.Enter)
				{
					flag = true;
				}
				if (ptr.renderData.renderSettings == PortalSideFlags.Enter && ptr.handle.side == PortalSide.Exit)
				{
					flag = true;
				}
				if (ptr.renderData.renderSettings == PortalSideFlags.None)
				{
					flag = true;
				}
				for (int j = 0; j < 4; j++)
				{
					float v = (j == 1 || j == 2) ? 1f : 0f;
					float v2 = (j == 2 || j == 3) ? 1f : 0f;
					vertexData[num + j] = new PortalRenderV2.Vertex(flag ? float3.zero : ptr.vertices[j], new half2((half)v, (half)v2));
				}
				indexData[num2] = (ushort)num;
				indexData[num2 + 1] = (ushort)(num + 1);
				indexData[num2 + 2] = (ushort)(num + 2);
				indexData[num2 + 3] = (ushort)num;
				indexData[num2 + 4] = (ushort)(num + 2);
				indexData[num2 + 5] = (ushort)(num + 3);
				subMeshes[i + 1] = new SubMeshDescriptor(num2, 6, MeshTopology.Triangles);
			}
			*subMeshes = new SubMeshDescriptor(0, spanLength * 6, MeshTopology.Triangles);
			int num3 = spanLength + 1;
			data.subMeshCount = num3;
			for (int k = 0; k < num3; k++)
			{
				data.SetSubMesh(k, subMeshes[k], MeshUpdateFlags.Default);
			}
		}

		// Token: 0x06002A98 RID: 10904 RVA: 0x0013E8E0 File Offset: 0x0013CAE0
		[BurstCompile(CompileSynchronously = true, DisableSafetyChecks = true)]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static void BurstRenderData$BurstManaged(in NativePortalScene nativeScene, int mainCullingMask, in FogData defaultFogData, float maxDistance, float farClipPlane, int screenArea, float minPortalPixelArea, bool doOcclusionPass, in float4x4 defaultProjGPU, in float4x4 defaultProj, in float4x4 mirrorMatrix, ref NativeList<PortalRenderV2.PortalView> portalViewStack, ref NativeList<PortalRenderV2.PrepassData> prepass, ref NativeList<PortalRenderV2.OnscreenPortalData> onscreenPortalData, ref NativeList<float4x4> cullingFrusta, ref NativeHashMap<int, ushort> textureStoreMap, float3* clipBufferA, float3* clipBufferB, float4* frustumPlanes, ref NativeList<PortalRenderV2.RenderData> portalRenders)
		{
			while (portalViewStack.Length > 0)
			{
				PortalRenderV2.PortalView portalView = portalViewStack[0];
				portalViewStack.RemoveAt(0);
				if (portalView.depth <= portalView.maxDepth)
				{
					CameraData camData = portalView.camData;
					float4x4 worldToCamera = camData.WorldToCamera;
					float4x4 cullingMatrix = camData.CullingMatrix;
					float3 position = camData.Position;
					float3 forward = camData.Forward;
					ushort num = (ushort)onscreenPortalData.Length;
					ushort onscreenPortalsBurst = PortalRenderV2.GetOnscreenPortalsBurst(nativeScene, &position, worldToCamera, &cullingMatrix, maxDistance, farClipPlane, portalView.ignoreIndex, portalView.depth, portalView.parentOnscreenIndex, frustumPlanes, clipBufferA, clipBufferB, screenArea, minPortalPixelArea, defaultProj, ref cullingFrusta, ref onscreenPortalData);
					if (onscreenPortalsBurst != 0)
					{
						PortalRenderV2.PrepassData prepassData = new PortalRenderV2.PrepassData(-3, portalView.parentHandleIndex, worldToCamera, ushort.MaxValue, portalView.clipPlane, portalView.inMirroredSpace);
						prepass.Add(prepassData);
						for (int i = 0; i < (int)onscreenPortalsBurst; i++)
						{
							ushort num2 = (ushort)((int)num + i);
							PortalRenderV2.OnscreenPortalData onscreenPortalData2 = onscreenPortalData[(int)num2];
							prepassData = new PortalRenderV2.PrepassData((int)onscreenPortalData2.handleIndex, portalView.parentHandleIndex, worldToCamera, num2, portalView.clipPlane, portalView.inMirroredSpace);
							prepass.Add(prepassData);
						}
						if (doOcclusionPass)
						{
							prepassData = new PortalRenderV2.PrepassData(-2, portalView.parentHandleIndex, worldToCamera, ushort.MaxValue, portalView.clipPlane, portalView.inMirroredSpace);
							prepass.Add(prepassData);
						}
						if (portalView.parentHandleIndex != 65535)
						{
							prepassData = new PortalRenderV2.PrepassData(-1, portalView.parentHandleIndex, portalView.parentViewMatrix, ushort.MaxValue, portalView.parentClipPlane, portalView.inMirroredSpace);
							prepass.Add(prepassData);
						}
						portalViewStack.InsertRangeWithBeginEnd(0, (int)onscreenPortalsBurst);
						math.transpose(camData.CameraToWorld);
						float3 up = camData.Up;
						for (int j = 0; j < (int)onscreenPortalsBurst; j++)
						{
							ushort num3 = (ushort)((int)num + j);
							ushort handleIndex = onscreenPortalData[(int)num3].handleIndex;
							NativeList<NativePortal> renderPortals = nativeScene.renderPortals;
							NativePortal nativePortal = renderPortals[(int)handleIndex];
							PortalHandle handle = nativePortal.handle;
							Unity.Mathematics.Geometry.Plane plane = nativePortal.plane;
							if (!nativePortal.renderData.mirror)
							{
								int index = (int)((handle.side == PortalSide.Enter) ? (handleIndex + 1) : (handleIndex - 1));
								renderPortals = nativeScene.renderPortals;
								plane = renderPortals[index].plane;
							}
							ushort key = handleIndex;
							textureStoreMap[(int)key] = num3;
							int cullingMask;
							if (nativePortal.renderData.canSeePortalLayer)
							{
								cullingMask = (mainCullingMask | 1073741824);
							}
							else
							{
								cullingMask = (mainCullingMask & -1073741825);
							}
							float4 normalAndDistance = nativePortal.plane.NormalAndDistance;
							float3 @float;
							float3 forward2;
							float3 up2;
							if (nativePortal.renderData.mirror)
							{
								float num4 = -math.dot(normalAndDistance.xyz, position) - normalAndDistance.w;
								@float = position + 2f * num4 * normalAndDistance.xyz;
								forward2 = math.reflect(forward, normalAndDistance.xyz);
								up2 = math.reflect(up, normalAndDistance.xyz);
							}
							else
							{
								float4x4 travelMatrix = nativePortal.travelMatrix;
								@float = math.transform(travelMatrix, position);
								forward2 = math.rotate(travelMatrix, forward);
								up2 = math.rotate(travelMatrix, up);
							}
							quaternion quaternion = quaternion.LookRotation(forward2, up2);
							CameraData cameraData = CameraData.FromValues(@float, quaternion, cullingMask);
							Matrix4x4 matrix4x;
							if (nativePortal.renderData.mirror)
							{
								matrix4x = math.mul(math.mul(cullingFrusta[(int)num3], mirrorMatrix), cameraData.WorldToCamera);
								cameraData.CullingMatrix = matrix4x;
							}
							else
							{
								matrix4x = math.mul(cullingFrusta[(int)num3], cameraData.WorldToCamera);
								cameraData.CullingMatrix = matrix4x;
							}
							bool flag = nativePortal.renderData.mirror ^ portalView.inMirroredSpace;
							int maxRecursions = nativePortal.renderData.maxRecursions;
							FogData fogData = nativePortal.renderData.overrideFog ? nativePortal.renderData.fogData : portalView.lastFogData;
							PortalRenderV2.RenderData renderData = new PortalRenderV2.RenderData
							{
								viewPos = @float,
								viewRot = quaternion,
								enterViewMatrix = worldToCamera,
								cullingMatrix = matrix4x,
								parentIndex = portalView.parentHandleIndex,
								parentViewMatrix = portalView.parentViewMatrix,
								handleIndex = handleIndex,
								onscreenIndex = num3,
								inMirroredSpace = portalView.inMirroredSpace,
								outMirroredSpace = flag,
								canSeeItself = nativePortal.renderData.canSeeItself,
								cullingMask = cullingMask,
								depth = portalView.depth,
								maxDepth = maxRecursions,
								useFog = (fogData.useFog == 1),
								fogColor = fogData.fogColor,
								fogStart = fogData.fogStart,
								fogEnd = fogData.fogEnd,
								clipPlane = plane
							};
							portalRenders.Add(renderData);
							int ignoreIndex = (int)(nativePortal.renderData.mirror ? handleIndex : ((handle.side == PortalSide.Enter) ? (handleIndex + 1) : (handleIndex - 1)));
							portalViewStack[j] = new PortalRenderV2.PortalView
							{
								camData = cameraData,
								depth = portalView.depth + 1,
								maxDepth = nativePortal.renderData.maxRecursions,
								parentHandleIndex = handleIndex,
								parentOnscreenIndex = (int)num3,
								ignoreIndex = ignoreIndex,
								inMirroredSpace = flag,
								parentViewMatrix = worldToCamera,
								lastFogData = fogData,
								clipPlane = plane,
								parentClipPlane = portalView.clipPlane
							};
						}
					}
				}
			}
		}

		// Token: 0x06002A99 RID: 10905 RVA: 0x0013EEA0 File Offset: 0x0013D0A0
		[BurstCompile(CompileSynchronously = true, DisableSafetyChecks = true)]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal static void SortPortals$BurstManaged(ref NativeArray<PortalRenderV2.OnscreenPortalData> data, ref NativeArray<int> indices)
		{
			int length = data.Length;
			for (int i = 0; i < length; i++)
			{
				indices[i] = i;
			}
			PortalRenderV2.DepthComparer comp = new PortalRenderV2.DepthComparer
			{
				Data = data
			};
			indices.Sort(comp);
			for (int j = 0; j < length; j++)
			{
				int index = indices[j];
				PortalRenderV2.OnscreenPortalData value = data[index];
				value.depthSortedIndex = j;
				data[index] = value;
			}
		}

		// Token: 0x06002A9A RID: 10906 RVA: 0x0013EF24 File Offset: 0x0013D124
		[BurstCompile(CompileSynchronously = true, DisableSafetyChecks = true)]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static void ExtractFrustumPlanes$BurstManaged(float4x4* matrix, float4* planes)
		{
			float4x4 float4x = *matrix;
			float4 rhs = new float4(float4x.c0.x, float4x.c1.x, float4x.c2.x, float4x.c3.x);
			float4 rhs2 = new float4(float4x.c0.y, float4x.c1.y, float4x.c2.y, float4x.c3.y);
			float4 lhs = new float4(float4x.c0.w, float4x.c1.w, float4x.c2.w, float4x.c3.w);
			*planes = math.normalize(lhs + rhs);
			planes[1] = math.normalize(lhs - rhs);
			planes[2] = math.normalize(lhs + rhs2);
			planes[3] = math.normalize(lhs - rhs2);
		}

		// Token: 0x06002A9B RID: 10907 RVA: 0x0013F034 File Offset: 0x0013D234
		[BurstCompile(CompileSynchronously = true, DisableSafetyChecks = true)]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static ushort GetOnscreenPortalsBurst$BurstManaged(in NativePortalScene scene, float3* enterPos, in float4x4 enterViewM, float4x4* enterCullM, float maxDistance, float farClipPlane, int ignoreIndex, int depth, int parentOnscreenIndex, float4* frustumPlanes, float3* clipBufferA, float3* clipBufferB, int screenArea, float minPortalPixelArea, in float4x4 defaultProjectionMatrix, ref NativeList<float4x4> cullingFrusta, ref NativeList<PortalRenderV2.OnscreenPortalData> onscreenPortalData)
		{
			PortalRenderV2.ExtractFrustumPlanes(enterCullM, frustumPlanes);
			float3 @float = *enterPos;
			float4 float2 = float4.zero;
			if (ignoreIndex != -1)
			{
				NativeList<NativePortal> renderPortals = scene.renderPortals;
				float2 = -renderPortals[ignoreIndex].plane.NormalAndDistance;
				frustumPlanes[4] = float2;
			}
			else
			{
				float3 float3 = new float3(-enterViewM.c0.z, -enterViewM.c1.z, -enterViewM.c2.z);
				frustumPlanes[4] = new float4(float3, -math.dot(float3, @float));
			}
			ushort num = 0;
			int length = scene.renderPortals.Length;
			for (int i = 0; i < length; i++)
			{
				if (ignoreIndex != i)
				{
					NativeList<NativePortal> renderPortals = scene.renderPortals;
					NativePortal nativePortal = renderPortals[i];
					if ((nativePortal.renderData.renderSettings != PortalSideFlags.Exit || nativePortal.handle.side != PortalSide.Enter) && (nativePortal.renderData.renderSettings != PortalSideFlags.Enter || nativePortal.handle.side != PortalSide.Exit) && nativePortal.renderData.renderSettings != PortalSideFlags.None && (depth <= 0 || nativePortal.renderData.appearsInRecursions))
					{
						float4 normalAndDistance = nativePortal.plane.NormalAndDistance;
						if (math.dot(normalAndDistance.xyz, @float) + normalAndDistance.w <= 0f && math.distance(@float, nativePortal.transform.center) <= maxDistance)
						{
							if (ignoreIndex != -1)
							{
								bool flag = false;
								for (int j = 0; j < 4; j++)
								{
									if (math.dot(float2.xyz, nativePortal.vertices[j]) + float2.w > 0f)
									{
										flag = true;
										break;
									}
								}
								if (!flag)
								{
									goto IL_2A5;
								}
							}
							for (int k = 0; k < 4; k++)
							{
								clipBufferA[k] = nativePortal.vertices[k];
							}
							int num2;
							bool flag2 = FrustumClipper.ClipQuadToCameraFrustum(frustumPlanes, clipBufferA, clipBufferB, out num2);
							float4 float4;
							float num3;
							if (num2 >= 3 && PortalRenderV2.CalculateCullingData(flag2 ? clipBufferB : clipBufferA, num2, enterViewM, defaultProjectionMatrix, screenArea, minPortalPixelArea, out float4, out num3))
							{
								float4x4 float4x = PortalRenderV2.Frustum(float4.x, float4.y, float4.z, float4.w, num3, farClipPlane);
								cullingFrusta.Add(float4x);
								PortalRenderV2.OnscreenPortalData onscreenPortalData2 = new PortalRenderV2.OnscreenPortalData
								{
									handleIndex = (ushort)i,
									depth = depth,
									parentOnscreenIndex = parentOnscreenIndex,
									depthSortedIndex = i,
									nearClip = num3
								};
								onscreenPortalData.Add(onscreenPortalData2);
								num += 1;
							}
						}
					}
				}
				IL_2A5:;
			}
			return num;
		}

		// Token: 0x06002A9C RID: 10908 RVA: 0x0013F2F8 File Offset: 0x0013D4F8
		[BurstCompile(CompileSynchronously = true, DisableSafetyChecks = true)]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static bool CalculateCullingData$BurstManaged(float3* clippedVerts, int count, in float4x4 enterViewM, in float4x4 proj, int screenArea, float areaThreshold, out float4 rectBounds, out float nearClip)
		{
			rectBounds = default(float4);
			nearClip = float.NegativeInfinity;
			for (int i = 0; i < count; i++)
			{
				float3 @float = math.transform(enterViewM, clippedVerts[i]);
				nearClip = math.max(@float.z, nearClip);
				clippedVerts[i] = @float;
			}
			float x = proj.c0.x;
			float y = proj.c1.y;
			float num = 0f;
			for (int j = 0; j < count; j++)
			{
				float3 float2 = clippedVerts[j];
				float3 float3 = clippedVerts[(j + 1) % count];
				float num2 = math.rcp(-float2.z);
				float num3 = math.rcp(-float3.z);
				float num4 = x * float2.x * num2;
				float num5 = y * float2.y * num2;
				float num6 = x * float3.x * num3;
				float num7 = y * float3.y * num3;
				num += num4 * num7 - num6 * num5;
			}
			if (math.abs(num) * 0.5f * (float)screenArea * 0.25f < areaThreshold)
			{
				return false;
			}
			float x2 = float.PositiveInfinity;
			float num8 = float.NegativeInfinity;
			float num9 = float.PositiveInfinity;
			float num10 = float.NegativeInfinity;
			for (int k = 0; k < count; k++)
			{
				float3 float4 = clippedVerts[k];
				float rhs = nearClip * math.rcp(float4.z);
				float4 *= rhs;
				x2 = math.min(x2, float4.x);
				num8 = math.max(num8, float4.x);
				num9 = math.min(num9, float4.y);
				num10 = math.max(num10, float4.y);
			}
			rectBounds = new float4(x2, num8, num9, num10);
			nearClip = -nearClip;
			return true;
		}

		// Token: 0x06002A9D RID: 10909 RVA: 0x0013F4FC File Offset: 0x0013D6FC
		[BurstCompile(CompileSynchronously = true, DisableSafetyChecks = true)]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static void UpdateOcclusionBurst$BurstManaged([NoAlias] ref NativeList<PortalRenderV2.OnscreenPortalData> data, ulong bitset, [NoAlias] ref NativeArray<bool> visibility)
		{
			int length = data.Length;
			PortalRenderV2.OnscreenPortalData* unsafeReadOnlyPtr = data.GetUnsafeReadOnlyPtr<PortalRenderV2.OnscreenPortalData>();
			bool* unsafePtr = (bool*)visibility.GetUnsafePtr<bool>();
			for (int i = 0; i < length; i++)
			{
				int depthSortedIndex = unsafeReadOnlyPtr[i].depthSortedIndex;
				if (depthSortedIndex < 64)
				{
					unsafePtr[i] = ((bitset & 1UL << depthSortedIndex) > 0UL);
				}
				else
				{
					int parentOnscreenIndex = unsafeReadOnlyPtr[i].parentOnscreenIndex;
					bool flag = false;
					for (int j = 0; j < 6; j++)
					{
						if (unsafeReadOnlyPtr[parentOnscreenIndex].depthSortedIndex < 64)
						{
							unsafePtr[i] = ((bitset & 1UL << unsafeReadOnlyPtr[parentOnscreenIndex].depthSortedIndex) > 0UL);
							flag = true;
							break;
						}
						parentOnscreenIndex = unsafeReadOnlyPtr[parentOnscreenIndex].parentOnscreenIndex;
					}
					if (!flag)
					{
						unsafePtr[i] = true;
					}
				}
			}
		}

		// Token: 0x04003494 RID: 13460
		private const int EVENT_BEGIN_READBACK = 1001;

		// Token: 0x04003495 RID: 13461
		private const int EVENT_FETCH_RESULTS = 1002;

		// Token: 0x04003496 RID: 13462
		[Space(10f)]
		public bool doOcclusionPass;

		// Token: 0x04003497 RID: 13463
		public Material portalCompositeMaterial;

		// Token: 0x04003498 RID: 13464
		public Material portalMaterial;

		// Token: 0x04003499 RID: 13465
		public Material portalBitset64DownsampleMat;

		// Token: 0x0400349A RID: 13466
		public Material fakeRecursionCopy;

		// Token: 0x0400349B RID: 13467
		public PortalScene scene;

		// Token: 0x0400349C RID: 13468
		public float obliqueCutoff = 0.5f;

		// Token: 0x0400349D RID: 13469
		public float minPortalPixelArea = 2f;

		// Token: 0x0400349E RID: 13470
		private UnityEngine.Plane[] frustumPlanes = new UnityEngine.Plane[6];

		// Token: 0x0400349F RID: 13471
		private float4[] frustumPlanesF4 = new float4[6];

		// Token: 0x040034A0 RID: 13472
		[HideInInspector]
		public Mesh totalPortalMesh;

		// Token: 0x040034A1 RID: 13473
		private Camera mainCam;

		// Token: 0x040034A2 RID: 13474
		private Camera portalCam;

		// Token: 0x040034A3 RID: 13475
		private NativeList<PortalRenderV2.PrepassData> prepassPortals;

		// Token: 0x040034A4 RID: 13476
		public NativeList<PortalRenderV2.RenderData> renderDatas;

		// Token: 0x040034A5 RID: 13477
		private CommandBuffer cb;

		// Token: 0x040034A6 RID: 13478
		private RenderTexture portalCompositeColor;

		// Token: 0x040034A7 RID: 13479
		private RenderTexture portalCompositeOutlineData;

		// Token: 0x040034A8 RID: 13480
		private RenderTargetIdentifier[] portalCompositeIdentifiers;

		// Token: 0x040034A9 RID: 13481
		private CommandBuffer recursionPortalDraw;

		// Token: 0x040034AA RID: 13482
		private CommandBuffer bloodOilCB;

		// Token: 0x040034AB RID: 13483
		private RenderTexture portalCompositeDepth;

		// Token: 0x040034AC RID: 13484
		private RenderTargetIdentifier portalCompositeDepthIdentifier;

		// Token: 0x040034AD RID: 13485
		[HideInInspector]
		public bool needsInit = true;

		// Token: 0x040034AE RID: 13486
		private int lastWidth;

		// Token: 0x040034AF RID: 13487
		private int lastHeight;

		// Token: 0x040034B0 RID: 13488
		private int screenArea;

		// Token: 0x040034B1 RID: 13489
		private PostProcessV2_Handler pph;

		// Token: 0x040034B2 RID: 13490
		[SerializeField]
		private Mesh occluderMesh;

		// Token: 0x040034B3 RID: 13491
		private RenderTexture portalOcclusionData;

		// Token: 0x040034B4 RID: 13492
		private RenderTargetIdentifier portalOcclusionDataIdentifier;

		// Token: 0x040034B5 RID: 13493
		private RenderTexture[] portalCompositeOcclusionData;

		// Token: 0x040034B6 RID: 13494
		private RenderTargetIdentifier[] portalCompositeOcclusionDataIdentifiers;

		// Token: 0x040034B7 RID: 13495
		private int bitsetMaxMip;

		// Token: 0x040034B8 RID: 13496
		public Texture2D testOcclusionMap;

		// Token: 0x040034B9 RID: 13497
		private float[] texArray;

		// Token: 0x040034BA RID: 13498
		private AsyncGPUReadbackRequest occlusionReadback;

		// Token: 0x040034BB RID: 13499
		private NativeList<PortalRenderV2.OnscreenPortalData> onscreenPortalData;

		// Token: 0x040034BC RID: 13500
		private NativeList<int> indexCache;

		// Token: 0x040034BD RID: 13501
		private NativeList<float4x4> cullingFrusta;

		// Token: 0x040034BE RID: 13502
		private float3[] clipBufferA = new float3[8];

		// Token: 0x040034BF RID: 13503
		private float3[] clipBufferB = new float3[8];

		// Token: 0x040034C0 RID: 13504
		private int portalDepthID = Shader.PropertyToID("_PortalDepth");

		// Token: 0x040034C1 RID: 13505
		private int portalOcclusionDataID = Shader.PropertyToID("_PortalOcclusionData");

		// Token: 0x040034C2 RID: 13506
		private int portalCompositeColorID = Shader.PropertyToID("_PortalCompositeColor");

		// Token: 0x040034C3 RID: 13507
		private int portalCompositeOutlineDatahID = Shader.PropertyToID("_PortalCompositeOutlineData");

		// Token: 0x040034C4 RID: 13508
		private int portalDrawBitID = Shader.PropertyToID("_PortalDrawBit");

		// Token: 0x040034C5 RID: 13509
		private int portalVPMatrixID = Shader.PropertyToID("_PortalVPMatrix");

		// Token: 0x040034C6 RID: 13510
		private int portalCompositeOcclusionDataID = Shader.PropertyToID("_PortalCompositeOcclusion");

		// Token: 0x040034C7 RID: 13511
		private int InMirroredSpaceID = Shader.PropertyToID("_InMirroredSpace");

		// Token: 0x040034C8 RID: 13512
		private int portalClipPlaneID = Shader.PropertyToID("_PortalClipPlane");

		// Token: 0x040034C9 RID: 13513
		private int skipOcclusionDiscardID = Shader.PropertyToID("_SkipOcclusionDiscard");

		// Token: 0x040034CA RID: 13514
		private int portalCamForwardID = Shader.PropertyToID("_PortalCamForward");

		// Token: 0x040034CB RID: 13515
		private List<PortalRenderV2.Vertex> portalMeshVertices = new List<PortalRenderV2.Vertex>();

		// Token: 0x040034CC RID: 13516
		private List<ushort> portalMeshIndices = new List<ushort>();

		// Token: 0x040034CD RID: 13517
		private Matrix4x4 defaultProjectionMatrix;

		// Token: 0x040034CE RID: 13518
		private Matrix4x4 defaultProjectionMatrixMirrored;

		// Token: 0x040034CF RID: 13519
		private Matrix4x4 defaultProjectionMatrixGPU;

		// Token: 0x040034D0 RID: 13520
		private FogData defaultFogData;

		// Token: 0x040034D1 RID: 13521
		public static readonly int[] quadTriangleIndices = new int[]
		{
			0,
			1,
			2,
			0,
			2,
			3
		};

		// Token: 0x040034D2 RID: 13522
		private static readonly ManualResetEventSlim waitHandle = new ManualResetEventSlim();

		// Token: 0x040034D3 RID: 13523
		private float maxDistance = float.MaxValue;

		// Token: 0x040034D4 RID: 13524
		private ulong occlusionBitset;

		// Token: 0x040034D5 RID: 13525
		private static float4x4 mirrorMatrix = Matrix4x4.Scale(new Vector3(-1f, 1f, 1f));

		// Token: 0x040034D6 RID: 13526
		private CommandBuffer mainPortalDraw;

		// Token: 0x040034D7 RID: 13527
		[TupleElementNames(new string[]
		{
			"light",
			"type"
		})]
		private List<ValueTuple<Light, PortalRenderV2.PortalLightType>> tempPortalLights = new List<ValueTuple<Light, PortalRenderV2.PortalLightType>>(16);

		// Token: 0x040034D8 RID: 13528
		[TupleElementNames(new string[]
		{
			"light",
			"type",
			"travelMatrix",
			"portalPlane"
		})]
		private List<ValueTuple<Light, PortalRenderV2.PortalLightType, Matrix4x4, Vector4>> portalLights = new List<ValueTuple<Light, PortalRenderV2.PortalLightType, Matrix4x4, Vector4>>(16);

		// Token: 0x040034D9 RID: 13529
		private Vector4[] globalPortalLightPositions;

		// Token: 0x040034DA RID: 13530
		private Vector4[] globalPortalLightColors;

		// Token: 0x040034DB RID: 13531
		private Vector4[] globalPortalLightAttens;

		// Token: 0x040034DC RID: 13532
		private Vector4[] globalPortalLightDirs;

		// Token: 0x040034DD RID: 13533
		private Vector4[] globalPortalLightPlanes;

		// Token: 0x040034DE RID: 13534
		private int portalLightCount;

		// Token: 0x040034DF RID: 13535
		private Vector3[] reusableVerts;

		// Token: 0x040034E0 RID: 13536
		private NativeArray<bool> portalVisibility;

		// Token: 0x040034E1 RID: 13537
		private NativeHashMap<int, ushort> textureStoreMap;

		// Token: 0x040034E2 RID: 13538
		private static NativeList<PortalRenderV2.PortalView> portalViewStack;

		// Token: 0x040034E3 RID: 13539
		private VertexAttributeDescriptor[] vertexDescriptor;

		// Token: 0x040034E4 RID: 13540
		private static Matrix4x4 identityMatrix = Matrix4x4.identity;

		// Token: 0x020006E7 RID: 1767
		public struct OnscreenPortalData
		{
			// Token: 0x040034E5 RID: 13541
			public ushort handleIndex;

			// Token: 0x040034E6 RID: 13542
			public int depth;

			// Token: 0x040034E7 RID: 13543
			public int parentOnscreenIndex;

			// Token: 0x040034E8 RID: 13544
			public int depthSortedIndex;

			// Token: 0x040034E9 RID: 13545
			public float nearClip;
		}

		// Token: 0x020006E8 RID: 1768
		private struct Vertex
		{
			// Token: 0x06002A9E RID: 10910 RVA: 0x0013F5E2 File Offset: 0x0013D7E2
			public Vertex(float3 position, half2 uv)
			{
				this.position = position;
				this.uv = uv;
			}

			// Token: 0x040034EA RID: 13546
			public float3 position;

			// Token: 0x040034EB RID: 13547
			public half2 uv;
		}

		// Token: 0x020006E9 RID: 1769
		public enum PortalLightType
		{
			// Token: 0x040034ED RID: 13549
			Player,
			// Token: 0x040034EE RID: 13550
			Enemy,
			// Token: 0x040034EF RID: 13551
			Environment
		}

		// Token: 0x020006EA RID: 1770
		public struct RenderData
		{
			// Token: 0x040034F0 RID: 13552
			public Vector3 viewPos;

			// Token: 0x040034F1 RID: 13553
			public Quaternion viewRot;

			// Token: 0x040034F2 RID: 13554
			public Matrix4x4 enterViewMatrix;

			// Token: 0x040034F3 RID: 13555
			public Matrix4x4 cullingMatrix;

			// Token: 0x040034F4 RID: 13556
			public Matrix4x4 parentViewMatrix;

			// Token: 0x040034F5 RID: 13557
			public ushort parentIndex;

			// Token: 0x040034F6 RID: 13558
			public ushort handleIndex;

			// Token: 0x040034F7 RID: 13559
			public ushort onscreenIndex;

			// Token: 0x040034F8 RID: 13560
			internal bool inMirroredSpace;

			// Token: 0x040034F9 RID: 13561
			internal bool canSeeItself;

			// Token: 0x040034FA RID: 13562
			internal bool outMirroredSpace;

			// Token: 0x040034FB RID: 13563
			internal int cullingMask;

			// Token: 0x040034FC RID: 13564
			internal int depth;

			// Token: 0x040034FD RID: 13565
			internal int maxDepth;

			// Token: 0x040034FE RID: 13566
			internal bool useFog;

			// Token: 0x040034FF RID: 13567
			internal Color fogColor;

			// Token: 0x04003500 RID: 13568
			internal float fogStart;

			// Token: 0x04003501 RID: 13569
			internal float fogEnd;

			// Token: 0x04003502 RID: 13570
			internal float4 clipPlane;
		}

		// Token: 0x020006EB RID: 1771
		private struct PrepassData
		{
			// Token: 0x06002A9F RID: 10911 RVA: 0x0013F5F2 File Offset: 0x0013D7F2
			public PrepassData(int handleIndex, ushort parentHandleIndex, Matrix4x4 viewMatrix, ushort onscreenIndex, float4 clipPlane, bool inMirroredSpace)
			{
				this.handleIndex = handleIndex;
				this.parentHandleIndex = parentHandleIndex;
				this.viewMatrix = viewMatrix;
				this.onscreenIndex = onscreenIndex;
				this.inMirroredSpace = inMirroredSpace;
				this.clipPlane = clipPlane;
			}

			// Token: 0x04003503 RID: 13571
			public int handleIndex;

			// Token: 0x04003504 RID: 13572
			public ushort parentHandleIndex;

			// Token: 0x04003505 RID: 13573
			public float4x4 viewMatrix;

			// Token: 0x04003506 RID: 13574
			public ushort onscreenIndex;

			// Token: 0x04003507 RID: 13575
			public bool inMirroredSpace;

			// Token: 0x04003508 RID: 13576
			public float4 clipPlane;
		}

		// Token: 0x020006EC RID: 1772
		private struct PortalView
		{
			// Token: 0x04003509 RID: 13577
			public CameraData camData;

			// Token: 0x0400350A RID: 13578
			public int depth;

			// Token: 0x0400350B RID: 13579
			public int maxDepth;

			// Token: 0x0400350C RID: 13580
			public ushort parentHandleIndex;

			// Token: 0x0400350D RID: 13581
			public int parentOnscreenIndex;

			// Token: 0x0400350E RID: 13582
			public int ignoreIndex;

			// Token: 0x0400350F RID: 13583
			public bool inMirroredSpace;

			// Token: 0x04003510 RID: 13584
			public float4x4 parentViewMatrix;

			// Token: 0x04003511 RID: 13585
			public float4 clipPlane;

			// Token: 0x04003512 RID: 13586
			public float4 parentClipPlane;

			// Token: 0x04003513 RID: 13587
			public FogData lastFogData;
		}

		// Token: 0x020006ED RID: 1773
		public struct DepthComparer : IComparer<int>
		{
			// Token: 0x06002AA0 RID: 10912 RVA: 0x0013F628 File Offset: 0x0013D828
			public int Compare(int a, int b)
			{
				return this.Data[a].depth.CompareTo(this.Data[b].depth);
			}

			// Token: 0x04003514 RID: 13588
			[ReadOnly]
			public NativeArray<PortalRenderV2.OnscreenPortalData> Data;
		}

		// Token: 0x020006EF RID: 1775
		// (Invoke) Token: 0x06002AA5 RID: 10917
		internal unsafe delegate void RebuildMesh_00002A09$PostfixBurstDelegate(NativePortal* portalsSpan, in int spanLength, SubMeshDescriptor* subMeshes, ref Mesh.MeshData data);

		// Token: 0x020006F0 RID: 1776
		internal static class RebuildMesh_00002A09$BurstDirectCall
		{
			// Token: 0x06002AA8 RID: 10920 RVA: 0x0013F68A File Offset: 0x0013D88A
			[BurstDiscard]
			private unsafe static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (PortalRenderV2.RebuildMesh_00002A09$BurstDirectCall.Pointer == 0)
				{
					PortalRenderV2.RebuildMesh_00002A09$BurstDirectCall.Pointer = BurstCompiler.GetILPPMethodFunctionPointer2(PortalRenderV2.RebuildMesh_00002A09$BurstDirectCall.DeferredCompilation, methodof(PortalRenderV2.RebuildMesh$BurstManaged(NativePortal*, int*, SubMeshDescriptor*, Mesh.MeshData*)).MethodHandle, typeof(PortalRenderV2.RebuildMesh_00002A09$PostfixBurstDelegate).TypeHandle);
				}
				A_0 = PortalRenderV2.RebuildMesh_00002A09$BurstDirectCall.Pointer;
			}

			// Token: 0x06002AA9 RID: 10921 RVA: 0x0013F6B8 File Offset: 0x0013D8B8
			private static IntPtr GetFunctionPointer()
			{
				IntPtr result = (IntPtr)0;
				PortalRenderV2.RebuildMesh_00002A09$BurstDirectCall.GetFunctionPointerDiscard(ref result);
				return result;
			}

			// Token: 0x06002AAA RID: 10922 RVA: 0x0013F6D0 File Offset: 0x0013D8D0
			public unsafe static void Constructor()
			{
				PortalRenderV2.RebuildMesh_00002A09$BurstDirectCall.DeferredCompilation = BurstCompiler.CompileILPPMethod2(methodof(PortalRenderV2.RebuildMesh(NativePortal*, int*, SubMeshDescriptor*, Mesh.MeshData*)).MethodHandle);
			}

			// Token: 0x06002AAB RID: 10923 RVA: 0x00004B1B File Offset: 0x00002D1B
			public static void Initialize()
			{
			}

			// Token: 0x06002AAC RID: 10924 RVA: 0x0013F6E1 File Offset: 0x0013D8E1
			// Note: this type is marked as 'beforefieldinit'.
			static RebuildMesh_00002A09$BurstDirectCall()
			{
				PortalRenderV2.RebuildMesh_00002A09$BurstDirectCall.Constructor();
			}

			// Token: 0x06002AAD RID: 10925 RVA: 0x0013F6E8 File Offset: 0x0013D8E8
			public unsafe static void Invoke(NativePortal* portalsSpan, in int spanLength, SubMeshDescriptor* subMeshes, ref Mesh.MeshData data)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = PortalRenderV2.RebuildMesh_00002A09$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						calli(System.Void(ULTRAKILL.Portal.Native.NativePortal*,System.Int32&,UnityEngine.Rendering.SubMeshDescriptor*,UnityEngine.Mesh/MeshData&), portalsSpan, ref spanLength, subMeshes, ref data, functionPointer);
						return;
					}
				}
				PortalRenderV2.RebuildMesh$BurstManaged(portalsSpan, spanLength, subMeshes, ref data);
			}

			// Token: 0x04003517 RID: 13591
			private static IntPtr Pointer;

			// Token: 0x04003518 RID: 13592
			private static IntPtr DeferredCompilation;
		}

		// Token: 0x020006F1 RID: 1777
		// (Invoke) Token: 0x06002AAF RID: 10927
		internal unsafe delegate void BurstRenderData_00002A0A$PostfixBurstDelegate(in NativePortalScene nativeScene, int mainCullingMask, in FogData defaultFogData, float maxDistance, float farClipPlane, int screenArea, float minPortalPixelArea, bool doOcclusionPass, in float4x4 defaultProjGPU, in float4x4 defaultProj, in float4x4 mirrorMatrix, ref NativeList<PortalRenderV2.PortalView> portalViewStack, ref NativeList<PortalRenderV2.PrepassData> prepass, ref NativeList<PortalRenderV2.OnscreenPortalData> onscreenPortalData, ref NativeList<float4x4> cullingFrusta, ref NativeHashMap<int, ushort> textureStoreMap, float3* clipBufferA, float3* clipBufferB, float4* frustumPlanes, ref NativeList<PortalRenderV2.RenderData> portalRenders);

		// Token: 0x020006F2 RID: 1778
		internal static class BurstRenderData_00002A0A$BurstDirectCall
		{
			// Token: 0x06002AB2 RID: 10930 RVA: 0x0013F71F File Offset: 0x0013D91F
			[BurstDiscard]
			private unsafe static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (PortalRenderV2.BurstRenderData_00002A0A$BurstDirectCall.Pointer == 0)
				{
					PortalRenderV2.BurstRenderData_00002A0A$BurstDirectCall.Pointer = BurstCompiler.GetILPPMethodFunctionPointer2(PortalRenderV2.BurstRenderData_00002A0A$BurstDirectCall.DeferredCompilation, methodof(PortalRenderV2.BurstRenderData$BurstManaged(NativePortalScene*, int, FogData*, float, float, int, float, bool, float4x4*, float4x4*, float4x4*, NativeList<PortalRenderV2.PortalView>*, NativeList<PortalRenderV2.PrepassData>*, NativeList<PortalRenderV2.OnscreenPortalData>*, NativeList<float4x4>*, NativeHashMap<int, ushort>*, float3*, float3*, float4*, NativeList<PortalRenderV2.RenderData>*)).MethodHandle, typeof(PortalRenderV2.BurstRenderData_00002A0A$PostfixBurstDelegate).TypeHandle);
				}
				A_0 = PortalRenderV2.BurstRenderData_00002A0A$BurstDirectCall.Pointer;
			}

			// Token: 0x06002AB3 RID: 10931 RVA: 0x0013F74C File Offset: 0x0013D94C
			private static IntPtr GetFunctionPointer()
			{
				IntPtr result = (IntPtr)0;
				PortalRenderV2.BurstRenderData_00002A0A$BurstDirectCall.GetFunctionPointerDiscard(ref result);
				return result;
			}

			// Token: 0x06002AB4 RID: 10932 RVA: 0x0013F764 File Offset: 0x0013D964
			public unsafe static void Constructor()
			{
				PortalRenderV2.BurstRenderData_00002A0A$BurstDirectCall.DeferredCompilation = BurstCompiler.CompileILPPMethod2(methodof(PortalRenderV2.BurstRenderData(NativePortalScene*, int, FogData*, float, float, int, float, bool, float4x4*, float4x4*, float4x4*, NativeList<PortalRenderV2.PortalView>*, NativeList<PortalRenderV2.PrepassData>*, NativeList<PortalRenderV2.OnscreenPortalData>*, NativeList<float4x4>*, NativeHashMap<int, ushort>*, float3*, float3*, float4*, NativeList<PortalRenderV2.RenderData>*)).MethodHandle);
			}

			// Token: 0x06002AB5 RID: 10933 RVA: 0x00004B1B File Offset: 0x00002D1B
			public static void Initialize()
			{
			}

			// Token: 0x06002AB6 RID: 10934 RVA: 0x0013F775 File Offset: 0x0013D975
			// Note: this type is marked as 'beforefieldinit'.
			static BurstRenderData_00002A0A$BurstDirectCall()
			{
				PortalRenderV2.BurstRenderData_00002A0A$BurstDirectCall.Constructor();
			}

			// Token: 0x06002AB7 RID: 10935 RVA: 0x0013F77C File Offset: 0x0013D97C
			public unsafe static void Invoke(in NativePortalScene nativeScene, int mainCullingMask, in FogData defaultFogData, float maxDistance, float farClipPlane, int screenArea, float minPortalPixelArea, bool doOcclusionPass, in float4x4 defaultProjGPU, in float4x4 defaultProj, in float4x4 mirrorMatrix, ref NativeList<PortalRenderV2.PortalView> portalViewStack, ref NativeList<PortalRenderV2.PrepassData> prepass, ref NativeList<PortalRenderV2.OnscreenPortalData> onscreenPortalData, ref NativeList<float4x4> cullingFrusta, ref NativeHashMap<int, ushort> textureStoreMap, float3* clipBufferA, float3* clipBufferB, float4* frustumPlanes, ref NativeList<PortalRenderV2.RenderData> portalRenders)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = PortalRenderV2.BurstRenderData_00002A0A$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						calli(System.Void(ULTRAKILL.Portal.Native.NativePortalScene&,System.Int32,ULTRAKILL.Portal.Native.FogData&,System.Single,System.Single,System.Int32,System.Single,System.Boolean,Unity.Mathematics.float4x4&,Unity.Mathematics.float4x4&,Unity.Mathematics.float4x4&,Unity.Collections.NativeList`1<ULTRAKILL.Portal.PortalRenderV2/PortalView>&,Unity.Collections.NativeList`1<ULTRAKILL.Portal.PortalRenderV2/PrepassData>&,Unity.Collections.NativeList`1<ULTRAKILL.Portal.PortalRenderV2/OnscreenPortalData>&,Unity.Collections.NativeList`1<Unity.Mathematics.float4x4>&,Unity.Collections.NativeHashMap`2<System.Int32,System.UInt16>&,Unity.Mathematics.float3*,Unity.Mathematics.float3*,Unity.Mathematics.float4*,Unity.Collections.NativeList`1<ULTRAKILL.Portal.PortalRenderV2/RenderData>&), ref nativeScene, mainCullingMask, ref defaultFogData, maxDistance, farClipPlane, screenArea, minPortalPixelArea, doOcclusionPass, ref defaultProjGPU, ref defaultProj, ref mirrorMatrix, ref portalViewStack, ref prepass, ref onscreenPortalData, ref cullingFrusta, ref textureStoreMap, clipBufferA, clipBufferB, frustumPlanes, ref portalRenders, functionPointer);
						return;
					}
				}
				PortalRenderV2.BurstRenderData$BurstManaged(nativeScene, mainCullingMask, defaultFogData, maxDistance, farClipPlane, screenArea, minPortalPixelArea, doOcclusionPass, defaultProjGPU, defaultProj, mirrorMatrix, ref portalViewStack, ref prepass, ref onscreenPortalData, ref cullingFrusta, ref textureStoreMap, clipBufferA, clipBufferB, frustumPlanes, ref portalRenders);
			}

			// Token: 0x04003519 RID: 13593
			private static IntPtr Pointer;

			// Token: 0x0400351A RID: 13594
			private static IntPtr DeferredCompilation;
		}

		// Token: 0x020006F3 RID: 1779
		// (Invoke) Token: 0x06002AB9 RID: 10937
		internal delegate void SortPortals_00002A0B$PostfixBurstDelegate(ref NativeArray<PortalRenderV2.OnscreenPortalData> data, ref NativeArray<int> indices);

		// Token: 0x020006F4 RID: 1780
		internal static class SortPortals_00002A0B$BurstDirectCall
		{
			// Token: 0x06002ABC RID: 10940 RVA: 0x0013F7F3 File Offset: 0x0013D9F3
			[BurstDiscard]
			private unsafe static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (PortalRenderV2.SortPortals_00002A0B$BurstDirectCall.Pointer == 0)
				{
					PortalRenderV2.SortPortals_00002A0B$BurstDirectCall.Pointer = BurstCompiler.GetILPPMethodFunctionPointer2(PortalRenderV2.SortPortals_00002A0B$BurstDirectCall.DeferredCompilation, methodof(PortalRenderV2.SortPortals$BurstManaged(NativeArray<PortalRenderV2.OnscreenPortalData>*, NativeArray<int>*)).MethodHandle, typeof(PortalRenderV2.SortPortals_00002A0B$PostfixBurstDelegate).TypeHandle);
				}
				A_0 = PortalRenderV2.SortPortals_00002A0B$BurstDirectCall.Pointer;
			}

			// Token: 0x06002ABD RID: 10941 RVA: 0x0013F820 File Offset: 0x0013DA20
			private static IntPtr GetFunctionPointer()
			{
				IntPtr result = (IntPtr)0;
				PortalRenderV2.SortPortals_00002A0B$BurstDirectCall.GetFunctionPointerDiscard(ref result);
				return result;
			}

			// Token: 0x06002ABE RID: 10942 RVA: 0x0013F838 File Offset: 0x0013DA38
			public unsafe static void Constructor()
			{
				PortalRenderV2.SortPortals_00002A0B$BurstDirectCall.DeferredCompilation = BurstCompiler.CompileILPPMethod2(methodof(PortalRenderV2.SortPortals(NativeArray<PortalRenderV2.OnscreenPortalData>*, NativeArray<int>*)).MethodHandle);
			}

			// Token: 0x06002ABF RID: 10943 RVA: 0x00004B1B File Offset: 0x00002D1B
			public static void Initialize()
			{
			}

			// Token: 0x06002AC0 RID: 10944 RVA: 0x0013F849 File Offset: 0x0013DA49
			// Note: this type is marked as 'beforefieldinit'.
			static SortPortals_00002A0B$BurstDirectCall()
			{
				PortalRenderV2.SortPortals_00002A0B$BurstDirectCall.Constructor();
			}

			// Token: 0x06002AC1 RID: 10945 RVA: 0x0013F850 File Offset: 0x0013DA50
			public static void Invoke(ref NativeArray<PortalRenderV2.OnscreenPortalData> data, ref NativeArray<int> indices)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = PortalRenderV2.SortPortals_00002A0B$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						calli(System.Void(Unity.Collections.NativeArray`1<ULTRAKILL.Portal.PortalRenderV2/OnscreenPortalData>&,Unity.Collections.NativeArray`1<System.Int32>&), ref data, ref indices, functionPointer);
						return;
					}
				}
				PortalRenderV2.SortPortals$BurstManaged(ref data, ref indices);
			}

			// Token: 0x0400351B RID: 13595
			private static IntPtr Pointer;

			// Token: 0x0400351C RID: 13596
			private static IntPtr DeferredCompilation;
		}

		// Token: 0x020006F5 RID: 1781
		// (Invoke) Token: 0x06002AC3 RID: 10947
		internal unsafe delegate void ExtractFrustumPlanes_00002A0D$PostfixBurstDelegate(float4x4* matrix, float4* planes);

		// Token: 0x020006F6 RID: 1782
		internal static class ExtractFrustumPlanes_00002A0D$BurstDirectCall
		{
			// Token: 0x06002AC6 RID: 10950 RVA: 0x0013F883 File Offset: 0x0013DA83
			[BurstDiscard]
			private unsafe static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (PortalRenderV2.ExtractFrustumPlanes_00002A0D$BurstDirectCall.Pointer == 0)
				{
					PortalRenderV2.ExtractFrustumPlanes_00002A0D$BurstDirectCall.Pointer = BurstCompiler.GetILPPMethodFunctionPointer2(PortalRenderV2.ExtractFrustumPlanes_00002A0D$BurstDirectCall.DeferredCompilation, methodof(PortalRenderV2.ExtractFrustumPlanes$BurstManaged(float4x4*, float4*)).MethodHandle, typeof(PortalRenderV2.ExtractFrustumPlanes_00002A0D$PostfixBurstDelegate).TypeHandle);
				}
				A_0 = PortalRenderV2.ExtractFrustumPlanes_00002A0D$BurstDirectCall.Pointer;
			}

			// Token: 0x06002AC7 RID: 10951 RVA: 0x0013F8B0 File Offset: 0x0013DAB0
			private static IntPtr GetFunctionPointer()
			{
				IntPtr result = (IntPtr)0;
				PortalRenderV2.ExtractFrustumPlanes_00002A0D$BurstDirectCall.GetFunctionPointerDiscard(ref result);
				return result;
			}

			// Token: 0x06002AC8 RID: 10952 RVA: 0x0013F8C8 File Offset: 0x0013DAC8
			public unsafe static void Constructor()
			{
				PortalRenderV2.ExtractFrustumPlanes_00002A0D$BurstDirectCall.DeferredCompilation = BurstCompiler.CompileILPPMethod2(methodof(PortalRenderV2.ExtractFrustumPlanes(float4x4*, float4*)).MethodHandle);
			}

			// Token: 0x06002AC9 RID: 10953 RVA: 0x00004B1B File Offset: 0x00002D1B
			public static void Initialize()
			{
			}

			// Token: 0x06002ACA RID: 10954 RVA: 0x0013F8D9 File Offset: 0x0013DAD9
			// Note: this type is marked as 'beforefieldinit'.
			static ExtractFrustumPlanes_00002A0D$BurstDirectCall()
			{
				PortalRenderV2.ExtractFrustumPlanes_00002A0D$BurstDirectCall.Constructor();
			}

			// Token: 0x06002ACB RID: 10955 RVA: 0x0013F8E0 File Offset: 0x0013DAE0
			public unsafe static void Invoke(float4x4* matrix, float4* planes)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = PortalRenderV2.ExtractFrustumPlanes_00002A0D$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						calli(System.Void(Unity.Mathematics.float4x4*,Unity.Mathematics.float4*), matrix, planes, functionPointer);
						return;
					}
				}
				PortalRenderV2.ExtractFrustumPlanes$BurstManaged(matrix, planes);
			}

			// Token: 0x0400351D RID: 13597
			private static IntPtr Pointer;

			// Token: 0x0400351E RID: 13598
			private static IntPtr DeferredCompilation;
		}

		// Token: 0x020006F7 RID: 1783
		// (Invoke) Token: 0x06002ACD RID: 10957
		internal unsafe delegate ushort GetOnscreenPortalsBurst_00002A0E$PostfixBurstDelegate(in NativePortalScene scene, float3* enterPos, in float4x4 enterViewM, float4x4* enterCullM, float maxDistance, float farClipPlane, int ignoreIndex, int depth, int parentOnscreenIndex, float4* frustumPlanes, float3* clipBufferA, float3* clipBufferB, int screenArea, float minPortalPixelArea, in float4x4 defaultProjectionMatrix, ref NativeList<float4x4> cullingFrusta, ref NativeList<PortalRenderV2.OnscreenPortalData> onscreenPortalData);

		// Token: 0x020006F8 RID: 1784
		internal static class GetOnscreenPortalsBurst_00002A0E$BurstDirectCall
		{
			// Token: 0x06002AD0 RID: 10960 RVA: 0x0013F913 File Offset: 0x0013DB13
			[BurstDiscard]
			private unsafe static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (PortalRenderV2.GetOnscreenPortalsBurst_00002A0E$BurstDirectCall.Pointer == 0)
				{
					PortalRenderV2.GetOnscreenPortalsBurst_00002A0E$BurstDirectCall.Pointer = BurstCompiler.GetILPPMethodFunctionPointer2(PortalRenderV2.GetOnscreenPortalsBurst_00002A0E$BurstDirectCall.DeferredCompilation, methodof(PortalRenderV2.GetOnscreenPortalsBurst$BurstManaged(NativePortalScene*, float3*, float4x4*, float4x4*, float, float, int, int, int, float4*, float3*, float3*, int, float, float4x4*, NativeList<float4x4>*, NativeList<PortalRenderV2.OnscreenPortalData>*)).MethodHandle, typeof(PortalRenderV2.GetOnscreenPortalsBurst_00002A0E$PostfixBurstDelegate).TypeHandle);
				}
				A_0 = PortalRenderV2.GetOnscreenPortalsBurst_00002A0E$BurstDirectCall.Pointer;
			}

			// Token: 0x06002AD1 RID: 10961 RVA: 0x0013F940 File Offset: 0x0013DB40
			private static IntPtr GetFunctionPointer()
			{
				IntPtr result = (IntPtr)0;
				PortalRenderV2.GetOnscreenPortalsBurst_00002A0E$BurstDirectCall.GetFunctionPointerDiscard(ref result);
				return result;
			}

			// Token: 0x06002AD2 RID: 10962 RVA: 0x0013F958 File Offset: 0x0013DB58
			public unsafe static void Constructor()
			{
				PortalRenderV2.GetOnscreenPortalsBurst_00002A0E$BurstDirectCall.DeferredCompilation = BurstCompiler.CompileILPPMethod2(methodof(PortalRenderV2.GetOnscreenPortalsBurst(NativePortalScene*, float3*, float4x4*, float4x4*, float, float, int, int, int, float4*, float3*, float3*, int, float, float4x4*, NativeList<float4x4>*, NativeList<PortalRenderV2.OnscreenPortalData>*)).MethodHandle);
			}

			// Token: 0x06002AD3 RID: 10963 RVA: 0x00004B1B File Offset: 0x00002D1B
			public static void Initialize()
			{
			}

			// Token: 0x06002AD4 RID: 10964 RVA: 0x0013F969 File Offset: 0x0013DB69
			// Note: this type is marked as 'beforefieldinit'.
			static GetOnscreenPortalsBurst_00002A0E$BurstDirectCall()
			{
				PortalRenderV2.GetOnscreenPortalsBurst_00002A0E$BurstDirectCall.Constructor();
			}

			// Token: 0x06002AD5 RID: 10965 RVA: 0x0013F970 File Offset: 0x0013DB70
			public unsafe static ushort Invoke(in NativePortalScene scene, float3* enterPos, in float4x4 enterViewM, float4x4* enterCullM, float maxDistance, float farClipPlane, int ignoreIndex, int depth, int parentOnscreenIndex, float4* frustumPlanes, float3* clipBufferA, float3* clipBufferB, int screenArea, float minPortalPixelArea, in float4x4 defaultProjectionMatrix, ref NativeList<float4x4> cullingFrusta, ref NativeList<PortalRenderV2.OnscreenPortalData> onscreenPortalData)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = PortalRenderV2.GetOnscreenPortalsBurst_00002A0E$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						return calli(System.UInt16(ULTRAKILL.Portal.Native.NativePortalScene&,Unity.Mathematics.float3*,Unity.Mathematics.float4x4&,Unity.Mathematics.float4x4*,System.Single,System.Single,System.Int32,System.Int32,System.Int32,Unity.Mathematics.float4*,Unity.Mathematics.float3*,Unity.Mathematics.float3*,System.Int32,System.Single,Unity.Mathematics.float4x4&,Unity.Collections.NativeList`1<Unity.Mathematics.float4x4>&,Unity.Collections.NativeList`1<ULTRAKILL.Portal.PortalRenderV2/OnscreenPortalData>&), ref scene, enterPos, ref enterViewM, enterCullM, maxDistance, farClipPlane, ignoreIndex, depth, parentOnscreenIndex, frustumPlanes, clipBufferA, clipBufferB, screenArea, minPortalPixelArea, ref defaultProjectionMatrix, ref cullingFrusta, ref onscreenPortalData, functionPointer);
					}
				}
				return PortalRenderV2.GetOnscreenPortalsBurst$BurstManaged(scene, enterPos, enterViewM, enterCullM, maxDistance, farClipPlane, ignoreIndex, depth, parentOnscreenIndex, frustumPlanes, clipBufferA, clipBufferB, screenArea, minPortalPixelArea, defaultProjectionMatrix, ref cullingFrusta, ref onscreenPortalData);
			}

			// Token: 0x0400351F RID: 13599
			private static IntPtr Pointer;

			// Token: 0x04003520 RID: 13600
			private static IntPtr DeferredCompilation;
		}

		// Token: 0x020006F9 RID: 1785
		// (Invoke) Token: 0x06002AD7 RID: 10967
		internal unsafe delegate bool CalculateCullingData_00002A10$PostfixBurstDelegate(float3* clippedVerts, int count, in float4x4 enterViewM, in float4x4 proj, int screenArea, float areaThreshold, out float4 rectBounds, out float nearClip);

		// Token: 0x020006FA RID: 1786
		internal static class CalculateCullingData_00002A10$BurstDirectCall
		{
			// Token: 0x06002ADA RID: 10970 RVA: 0x0013F9DB File Offset: 0x0013DBDB
			[BurstDiscard]
			private unsafe static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (PortalRenderV2.CalculateCullingData_00002A10$BurstDirectCall.Pointer == 0)
				{
					PortalRenderV2.CalculateCullingData_00002A10$BurstDirectCall.Pointer = BurstCompiler.GetILPPMethodFunctionPointer2(PortalRenderV2.CalculateCullingData_00002A10$BurstDirectCall.DeferredCompilation, methodof(PortalRenderV2.CalculateCullingData$BurstManaged(float3*, int, float4x4*, float4x4*, int, float, float4*, float*)).MethodHandle, typeof(PortalRenderV2.CalculateCullingData_00002A10$PostfixBurstDelegate).TypeHandle);
				}
				A_0 = PortalRenderV2.CalculateCullingData_00002A10$BurstDirectCall.Pointer;
			}

			// Token: 0x06002ADB RID: 10971 RVA: 0x0013FA08 File Offset: 0x0013DC08
			private static IntPtr GetFunctionPointer()
			{
				IntPtr result = (IntPtr)0;
				PortalRenderV2.CalculateCullingData_00002A10$BurstDirectCall.GetFunctionPointerDiscard(ref result);
				return result;
			}

			// Token: 0x06002ADC RID: 10972 RVA: 0x0013FA20 File Offset: 0x0013DC20
			public unsafe static void Constructor()
			{
				PortalRenderV2.CalculateCullingData_00002A10$BurstDirectCall.DeferredCompilation = BurstCompiler.CompileILPPMethod2(methodof(PortalRenderV2.CalculateCullingData(float3*, int, float4x4*, float4x4*, int, float, float4*, float*)).MethodHandle);
			}

			// Token: 0x06002ADD RID: 10973 RVA: 0x00004B1B File Offset: 0x00002D1B
			public static void Initialize()
			{
			}

			// Token: 0x06002ADE RID: 10974 RVA: 0x0013FA31 File Offset: 0x0013DC31
			// Note: this type is marked as 'beforefieldinit'.
			static CalculateCullingData_00002A10$BurstDirectCall()
			{
				PortalRenderV2.CalculateCullingData_00002A10$BurstDirectCall.Constructor();
			}

			// Token: 0x06002ADF RID: 10975 RVA: 0x0013FA38 File Offset: 0x0013DC38
			public unsafe static bool Invoke(float3* clippedVerts, int count, in float4x4 enterViewM, in float4x4 proj, int screenArea, float areaThreshold, out float4 rectBounds, out float nearClip)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = PortalRenderV2.CalculateCullingData_00002A10$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						return calli(System.Boolean(Unity.Mathematics.float3*,System.Int32,Unity.Mathematics.float4x4&,Unity.Mathematics.float4x4&,System.Int32,System.Single,Unity.Mathematics.float4&,System.Single&), clippedVerts, count, ref enterViewM, ref proj, screenArea, areaThreshold, ref rectBounds, ref nearClip, functionPointer);
					}
				}
				return PortalRenderV2.CalculateCullingData$BurstManaged(clippedVerts, count, enterViewM, proj, screenArea, areaThreshold, out rectBounds, out nearClip);
			}

			// Token: 0x04003521 RID: 13601
			private static IntPtr Pointer;

			// Token: 0x04003522 RID: 13602
			private static IntPtr DeferredCompilation;
		}

		// Token: 0x020006FB RID: 1787
		// (Invoke) Token: 0x06002AE1 RID: 10977
		internal delegate void UpdateOcclusionBurst_00002A18$PostfixBurstDelegate([NoAlias] ref NativeList<PortalRenderV2.OnscreenPortalData> data, ulong bitset, [NoAlias] ref NativeArray<bool> visibility);

		// Token: 0x020006FC RID: 1788
		internal static class UpdateOcclusionBurst_00002A18$BurstDirectCall
		{
			// Token: 0x06002AE4 RID: 10980 RVA: 0x0013FA7F File Offset: 0x0013DC7F
			[BurstDiscard]
			private unsafe static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (PortalRenderV2.UpdateOcclusionBurst_00002A18$BurstDirectCall.Pointer == 0)
				{
					PortalRenderV2.UpdateOcclusionBurst_00002A18$BurstDirectCall.Pointer = BurstCompiler.GetILPPMethodFunctionPointer2(PortalRenderV2.UpdateOcclusionBurst_00002A18$BurstDirectCall.DeferredCompilation, methodof(PortalRenderV2.UpdateOcclusionBurst$BurstManaged(NativeList<PortalRenderV2.OnscreenPortalData>*, ulong, NativeArray<bool>*)).MethodHandle, typeof(PortalRenderV2.UpdateOcclusionBurst_00002A18$PostfixBurstDelegate).TypeHandle);
				}
				A_0 = PortalRenderV2.UpdateOcclusionBurst_00002A18$BurstDirectCall.Pointer;
			}

			// Token: 0x06002AE5 RID: 10981 RVA: 0x0013FAAC File Offset: 0x0013DCAC
			private static IntPtr GetFunctionPointer()
			{
				IntPtr result = (IntPtr)0;
				PortalRenderV2.UpdateOcclusionBurst_00002A18$BurstDirectCall.GetFunctionPointerDiscard(ref result);
				return result;
			}

			// Token: 0x06002AE6 RID: 10982 RVA: 0x0013FAC4 File Offset: 0x0013DCC4
			public unsafe static void Constructor()
			{
				PortalRenderV2.UpdateOcclusionBurst_00002A18$BurstDirectCall.DeferredCompilation = BurstCompiler.CompileILPPMethod2(methodof(PortalRenderV2.UpdateOcclusionBurst(NativeList<PortalRenderV2.OnscreenPortalData>*, ulong, NativeArray<bool>*)).MethodHandle);
			}

			// Token: 0x06002AE7 RID: 10983 RVA: 0x00004B1B File Offset: 0x00002D1B
			public static void Initialize()
			{
			}

			// Token: 0x06002AE8 RID: 10984 RVA: 0x0013FAD5 File Offset: 0x0013DCD5
			// Note: this type is marked as 'beforefieldinit'.
			static UpdateOcclusionBurst_00002A18$BurstDirectCall()
			{
				PortalRenderV2.UpdateOcclusionBurst_00002A18$BurstDirectCall.Constructor();
			}

			// Token: 0x06002AE9 RID: 10985 RVA: 0x0013FADC File Offset: 0x0013DCDC
			public static void Invoke([NoAlias] ref NativeList<PortalRenderV2.OnscreenPortalData> data, ulong bitset, [NoAlias] ref NativeArray<bool> visibility)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = PortalRenderV2.UpdateOcclusionBurst_00002A18$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						calli(System.Void(Unity.Collections.NativeList`1<ULTRAKILL.Portal.PortalRenderV2/OnscreenPortalData>&,System.UInt64,Unity.Collections.NativeArray`1<System.Boolean>&), ref data, bitset, ref visibility, functionPointer);
						return;
					}
				}
				PortalRenderV2.UpdateOcclusionBurst$BurstManaged(ref data, bitset, ref visibility);
			}

			// Token: 0x04003523 RID: 13603
			private static IntPtr Pointer;

			// Token: 0x04003524 RID: 13604
			private static IntPtr DeferredCompilation;
		}
	}
}
