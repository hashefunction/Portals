using System;
using System.Runtime.CompilerServices;
using Gravity;
using ULTRAKILL.Portal.Geometry;
using ULTRAKILL.Portal.Native;
using Unity.Burst;
using Unity.Mathematics;
using UnityEngine;

namespace ULTRAKILL.Portal
{
	// Token: 0x020006CC RID: 1740
	[BurstCompile]
	public class Portal : MonoBehaviour
	{
		// Token: 0x060029E4 RID: 10724 RVA: 0x00137F57 File Offset: 0x00136157
		public UnityEventPortalTravel onTravel(PortalSide side)
		{
			if (side != PortalSide.Enter)
			{
				return this.onExitTravel;
			}
			return this.onEntryTravel;
		}

		// Token: 0x060029E5 RID: 10725 RVA: 0x00137F6A File Offset: 0x0013616A
		public PortalTravellerFlags GetTravelFlags(PortalSide side)
		{
			if (side != PortalSide.Enter)
			{
				return this.exitTravelFlags;
			}
			return this.entryTravelFlags;
		}

		// Token: 0x060029E6 RID: 10726 RVA: 0x00137F7D File Offset: 0x0013617D
		public float LinkOffset(PortalSide side)
		{
			if (!this.overrideLinkOffset)
			{
				return 1.5f;
			}
			if (side != PortalSide.Enter)
			{
				return this.exitOffset;
			}
			return this.enterOffset;
		}

		// Token: 0x060029E7 RID: 10727 RVA: 0x00137FA0 File Offset: 0x001361A0
		private void Start()
		{
			MonoSingleton<PortalManagerV2>.Instance.AddPortal(this);
			if (this.supportInfiniteRecursion)
			{
				PlaneShape planeShape = (PlaneShape)this.shape;
				float num = planeShape.width / planeShape.height;
				int width = (num > 0f) ? 256 : Mathf.RoundToInt(256f * num);
				int height = (num > 0f) ? Mathf.RoundToInt(256f / num) : 256;
				this.fakeEnterTex = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
				this.fakeExitTex = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
			}
		}

		// Token: 0x060029E8 RID: 10728 RVA: 0x00138030 File Offset: 0x00136230
		public void SetNeedToStoreTexture(int currentOnscreenIndex, PortalSide side)
		{
			if (!this.supportInfiniteRecursion)
			{
				return;
			}
			if (side == PortalSide.Enter)
			{
				this.storeEnterThisFrame = true;
				this.enterOnscreenIndex = currentOnscreenIndex;
				return;
			}
			this.storeExitThisFrame = true;
			this.exitOnscreenIndex = currentOnscreenIndex;
		}

		// Token: 0x060029E9 RID: 10729 RVA: 0x0013805C File Offset: 0x0013625C
		internal unsafe void TryStoreTexture(int onscreenHandleIndex, ref Matrix4x4 enterProjectionMatrix, ref Matrix4x4 enterViewMatrix, RenderTexture portalCompositeColor, PortalSide side)
		{
			if (!this.supportInfiniteRecursion)
			{
				return;
			}
			bool flag = side == PortalSide.Enter;
			int num = flag ? this.enterOnscreenIndex : this.exitOnscreenIndex;
			bool flag2 = flag ? this.storeEnterThisFrame : this.storeExitThisFrame;
			if (onscreenHandleIndex == num && flag2)
			{
				if (flag)
				{
					this.storeEnterThisFrame = false;
				}
				else
				{
					this.storeExitThisFrame = false;
				}
				RenderTexture dest = flag ? this.fakeEnterTex : this.fakeExitTex;
				Matrix4x4 value = enterProjectionMatrix * enterViewMatrix;
				Material fakeRecursionCopy = MonoSingleton<PortalManagerV2>.Instance.render.fakeRecursionCopy;
				NativePortalScene nativeScene = MonoSingleton<PortalManagerV2>.Instance.Scene.nativeScene;
				PortalHandle portalHandle = new PortalHandle(base.GetInstanceID(), side);
				NativePortal nativePortal = *nativeScene.LookupPortal(portalHandle);
				if (!nativePortal.valid)
				{
					return;
				}
				PortalVertices vertices = nativePortal.vertices;
				Vector4[] values = new Vector4[]
				{
					new Vector4(vertices.v0.x, vertices.v0.y, vertices.v0.z, 1f),
					new Vector4(vertices.v1.x, vertices.v1.y, vertices.v1.z, 1f),
					new Vector4(vertices.v2.x, vertices.v2.y, vertices.v2.z, 1f),
					new Vector4(vertices.v3.x, vertices.v3.y, vertices.v3.z, 1f)
				};
				fakeRecursionCopy.SetVectorArray("_PortalCorners", values);
				fakeRecursionCopy.SetMatrix("_PortalMatrix", value);
				Graphics.Blit(portalCompositeColor, dest, fakeRecursionCopy);
			}
		}

		// Token: 0x060029EA RID: 10730 RVA: 0x00138238 File Offset: 0x00136438
		private void OnEnable()
		{
			VirtualAudioListener virtualAudioListener;
			if (base.TryGetComponent<VirtualAudioListener>(out virtualAudioListener))
			{
				virtualAudioListener.enabled = true;
			}
			VirtualAudioOutput virtualAudioOutput;
			if (base.TryGetComponent<VirtualAudioOutput>(out virtualAudioOutput))
			{
				virtualAudioOutput.enabled = true;
			}
		}

		// Token: 0x060029EB RID: 10731 RVA: 0x00138268 File Offset: 0x00136468
		private void OnDisable()
		{
			VirtualAudioListener virtualAudioListener;
			if (base.TryGetComponent<VirtualAudioListener>(out virtualAudioListener))
			{
				virtualAudioListener.enabled = false;
			}
			VirtualAudioOutput virtualAudioOutput;
			if (base.TryGetComponent<VirtualAudioOutput>(out virtualAudioOutput))
			{
				virtualAudioOutput.enabled = false;
			}
		}

		// Token: 0x060029EC RID: 10732 RVA: 0x00138297 File Offset: 0x00136497
		private void OnDrawGizmosSelected()
		{
			if (!(this.entry == null))
			{
				this.exit == null;
			}
		}

		// Token: 0x060029ED RID: 10733 RVA: 0x001382B4 File Offset: 0x001364B4
		private void OnDrawGizmos()
		{
			if (this.entry == null || this.exit == null)
			{
				return;
			}
			PortalTransform portalTransform = new PortalTransform();
			Matrix4x4 m = Matrix4x4.TRS(this.entry.position, this.entry.rotation, Vector3.one);
			Matrix4x4 matrix4x = Matrix4x4.Inverse(m);
			portalTransform.UpdateTransform(ref matrix4x, ref m);
			PortalTransform portalTransform2 = new PortalTransform();
			Matrix4x4 m2 = Matrix4x4.TRS(this.exit.position, this.exit.rotation, Vector3.one);
			Matrix4x4 matrix4x2 = Matrix4x4.Inverse(m2);
			portalTransform2.UpdateTransform(ref matrix4x2, ref m2);
			this.shape.DrawDebug(portalTransform, 0f, Color.grey);
			this.shape.DrawDebug(portalTransform2, 0f, Color.grey);
		}

		// Token: 0x060029EE RID: 10734 RVA: 0x0013837D File Offset: 0x0013657D
		[BurstCompile(CompileSynchronously = true, DisableSafetyChecks = true)]
		private unsafe static void UpdatePortalBurst([NoAlias] Portal.PortalBurstData* d)
		{
			Portal.UpdatePortalBurst_00002980$BurstDirectCall.Invoke(d);
		}

		// Token: 0x060029EF RID: 10735 RVA: 0x00138385 File Offset: 0x00136585
		public void SetUpdatedSkyFog(PortalSide side)
		{
			this.SetUpdatedSkyFog(side == PortalSide.Enter);
		}

		// Token: 0x060029F0 RID: 10736 RVA: 0x00138391 File Offset: 0x00136591
		public void SetEnterSkyFog()
		{
			this.SetUpdatedSkyFog(true);
		}

		// Token: 0x060029F1 RID: 10737 RVA: 0x0013839A File Offset: 0x0013659A
		public void SetExitSkyFog()
		{
			this.SetUpdatedSkyFog(false);
		}

		// Token: 0x060029F2 RID: 10738 RVA: 0x001383A4 File Offset: 0x001365A4
		private void SetUpdatedSkyFog(bool isEnter)
		{
			if (this.enableOverrideFog)
			{
				RenderSettings.fog = (isEnter ? this.useFogEnter : this.useFogExit);
				RenderSettings.fogColor = (isEnter ? this.overrideFogColorEnter : this.overrideFogColorExit);
				RenderSettings.fogStartDistance = (isEnter ? this.overrideFogStartEnter : this.overrideFogStartExit);
				RenderSettings.fogEndDistance = (isEnter ? this.overrideFogEndEnter : this.overrideFogEndExit);
			}
			Material material = isEnter ? this.overrideSkyboxEnter : this.overrideSkyboxExit;
			if (material != null)
			{
				RenderSettings.skybox = material;
			}
		}

		// Token: 0x060029F3 RID: 10739 RVA: 0x00138432 File Offset: 0x00136632
		public PlaneShape GetShape()
		{
			return (PlaneShape)this.shape;
		}

		// Token: 0x060029F4 RID: 10740 RVA: 0x00138440 File Offset: 0x00136640
		[Obsolete("Use NativePortal directly instead where possible")]
		public unsafe Matrix4x4 GetTravelMatrix(PortalSide side)
		{
			PortalScene scene = MonoSingleton<PortalManagerV2>.Instance.Scene;
			PortalHandle portalHandle = new PortalHandle(base.GetInstanceID(), side);
			NativePortal nativePortal = *scene.nativeScene.LookupPortal(portalHandle);
			return nativePortal.travelMatrixManaged;
		}

		// Token: 0x060029F5 RID: 10741 RVA: 0x00138480 File Offset: 0x00136680
		[Obsolete("Use NativePortal directly instead where possible")]
		public unsafe NativePortalTransform GetTransform(PortalSide side)
		{
			PortalScene scene = MonoSingleton<PortalManagerV2>.Instance.Scene;
			PortalHandle portalHandle = new PortalHandle(base.GetInstanceID(), side);
			return scene.nativeScene.LookupPortal(portalHandle)->transform;
		}

		// Token: 0x170003CF RID: 975
		// (get) Token: 0x060029F6 RID: 10742 RVA: 0x001384BA File Offset: 0x001366BA
		public NativePortalTransform entryTransform
		{
			get
			{
				return this.GetTransform(PortalSide.Enter);
			}
		}

		// Token: 0x170003D0 RID: 976
		// (get) Token: 0x060029F7 RID: 10743 RVA: 0x001384C3 File Offset: 0x001366C3
		public NativePortalTransform exitTransform
		{
			get
			{
				return this.GetTransform(PortalSide.Exit);
			}
		}

		// Token: 0x060029FA RID: 10746 RVA: 0x001385DC File Offset: 0x001367DC
		[BurstCompile(CompileSynchronously = true, DisableSafetyChecks = true)]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static void UpdatePortalBurst$BurstManaged([NoAlias] Portal.PortalBurstData* d)
		{
			float3 @float = *(float3*)d->entryPos;
			quaternion rotation = *(quaternion*)d->entryRot;
			float3 float2 = *(float3*)d->exitPos;
			quaternion rotation2 = *(quaternion*)d->exitRot;
			float3 float3 = *(float3*)d->entryFwd;
			float3 float4 = *(float3*)d->exitFwd;
			float4x4 b = *d->portalScale;
			float4x4 b2 = *d->portalScaleInv;
			float4x4 float4x = float4x4.TRS(@float, rotation, new float3(1));
			float4x4 float4x2 = math.fastinverse(float4x);
			float4x4 float4x3 = float4x4.TRS(float2, rotation2, new float3(1));
			float4x4 float4x4 = math.fastinverse(float4x3);
			*d->outTravel = math.mul(math.mul(float4x3, b), float4x2);
			*d->outTravelRev = math.mul(math.mul(float4x, b2), float4x4);
			*d->entryBase = float4x;
			d->entryBase[1] = float4x2;
			float3* ptr = (float3*)(d->entryBase + 2);
			*ptr = float4x.c3.xyz;
			ptr[1] = float4x.c2.xyz;
			ptr[2] = float4x.c1.xyz;
			ptr[3] = float4x.c0.xyz;
			ptr[4] = -ptr[3];
			ptr[5] = -ptr[2];
			ptr[6] = -ptr[1];
			*d->exitBase = float4x3;
			d->exitBase[1] = float4x4;
			float3* ptr2 = (float3*)(d->exitBase + 2);
			*ptr2 = float4x3.c3.xyz;
			ptr2[1] = float4x3.c2.xyz;
			ptr2[2] = float4x3.c1.xyz;
			ptr2[3] = float4x3.c0.xyz;
			ptr2[4] = -ptr2[3];
			ptr2[5] = -ptr2[2];
			ptr2[6] = -ptr2[1];
			*d->outEntryPlane = new float4(float3, -math.dot(float3, @float));
			*d->outExitPlane = new float4(float4, -math.dot(float4, float2));
			float4 rhs = new float4(-d->hW, d->hW, d->hW, -d->hW);
			float4 rhs2 = new float4(d->hH, d->hH, -d->hH, -d->hH);
			float4 float5 = float4x.c0.x * rhs + float4x.c1.x * rhs2 + float4x.c3.x;
			float4 float6 = float4x.c0.y * rhs + float4x.c1.y * rhs2 + float4x.c3.y;
			float4 float7 = float4x.c0.z * rhs + float4x.c1.z * rhs2 + float4x.c3.z;
			float4 float8 = float4x3.c0.x * rhs + float4x3.c1.x * rhs2 + float4x3.c3.x;
			float4 float9 = float4x3.c0.y * rhs + float4x3.c1.y * rhs2 + float4x3.c3.y;
			float4 float10 = float4x3.c0.z * rhs + float4x3.c1.z * rhs2 + float4x3.c3.z;
			bool infiniteRecursion = d->infiniteRecursion;
			for (int i = 0; i < 4; i++)
			{
				d->enterVerts[i] = new float3(float5[i], float6[i], float7[i]);
				d->exitVerts[i] = new float3(float8[i], float9[i], float10[i]);
				if (infiniteRecursion)
				{
					d->enterVertsVec4[i] = new float4(float5[i], float6[i], float7[i], 1f);
					d->exitVertsVec4[i] = new float4(float8[i], float9[i], float10[i], 1f);
				}
			}
		}

		// Token: 0x040033E8 RID: 13288
		public static readonly float4x4 PORTAL_SCALE = Matrix4x4.Scale(new Vector3(-1f, 1f, -1f));

		// Token: 0x040033E9 RID: 13289
		public static readonly float4x4 PORTAL_SCALE_INV = Matrix4x4.Scale(new Vector3(-1f, 1f, -1f)).inverse;

		// Token: 0x040033EA RID: 13290
		[Header("Shape")]
		[SerializeReference]
		public IPortalShape shape;

		// Token: 0x040033EB RID: 13291
		[Header("Linked Portals")]
		public Transform entry;

		// Token: 0x040033EC RID: 13292
		public bool usePerceivedGravityOnEnter;

		// Token: 0x040033ED RID: 13293
		public bool forceOrthogonalGravityOnEnter;

		// Token: 0x040033EE RID: 13294
		public GravityVolume enterGravityVolume;

		// Token: 0x040033EF RID: 13295
		[Space]
		public Transform exit;

		// Token: 0x040033F0 RID: 13296
		public bool usePerceivedGravityOnExit;

		// Token: 0x040033F1 RID: 13297
		public bool forceOrthogonalGravityOnExit;

		// Token: 0x040033F2 RID: 13298
		public GravityVolume exitGravityVolume;

		// Token: 0x040033F3 RID: 13299
		public float disableRange;

		// Token: 0x040033F4 RID: 13300
		[Header("Events")]
		public UnityEventPortalTravel onEntryTravel;

		// Token: 0x040033F5 RID: 13301
		public UnityEventPortalTravel onExitTravel;

		// Token: 0x040033F6 RID: 13302
		[Header("Settings")]
		public PortalTravellerFlags entryTravelFlags = PortalTravellerFlags.Player | PortalTravellerFlags.PlayerProjectile | PortalTravellerFlags.Enemy | PortalTravellerFlags.EnemyProjectile | PortalTravellerFlags.Other;

		// Token: 0x040033F7 RID: 13303
		public PortalTravellerFlags exitTravelFlags = PortalTravellerFlags.Player | PortalTravellerFlags.PlayerProjectile | PortalTravellerFlags.Enemy | PortalTravellerFlags.EnemyProjectile | PortalTravellerFlags.Other;

		// Token: 0x040033F8 RID: 13304
		public bool passThroughNonTraversals = true;

		// Token: 0x040033F9 RID: 13305
		public const float DEFAULT_OFFSET = 1.5f;

		// Token: 0x040033FA RID: 13306
		public bool overrideLinkOffset;

		// Token: 0x040033FB RID: 13307
		public float enterOffset = 1.5f;

		// Token: 0x040033FC RID: 13308
		public float exitOffset = 1.5f;

		// Token: 0x040033FD RID: 13309
		public float additionalSampleThreshold;

		// Token: 0x040033FE RID: 13310
		public bool isMultiPanel;

		// Token: 0x040033FF RID: 13311
		[Space]
		public PortalClippingMethod clippingMethod;

		// Token: 0x04003400 RID: 13312
		public PortalSideFlags renderSettings = PortalSideFlags.Enter | PortalSideFlags.Exit;

		// Token: 0x04003401 RID: 13313
		public bool mirror;

		// Token: 0x04003402 RID: 13314
		public bool appearsInRecursions = true;

		// Token: 0x04003403 RID: 13315
		public bool canSeeItself = true;

		// Token: 0x04003404 RID: 13316
		public bool canSeePortalLayer = true;

		// Token: 0x04003405 RID: 13317
		public bool allowCameraTraversals;

		// Token: 0x04003406 RID: 13318
		public bool canHearAudio = true;

		// Token: 0x04003407 RID: 13319
		public bool consumeAudio;

		// Token: 0x04003408 RID: 13320
		public bool supportInfiniteRecursion;

		// Token: 0x04003409 RID: 13321
		public bool updateLimboSkybox;

		// Token: 0x0400340A RID: 13322
		[Space]
		public float minimumEntrySideSpeed;

		// Token: 0x0400340B RID: 13323
		public float minimumExitSideSpeed;

		// Token: 0x0400340C RID: 13324
		public int maxRecursions = 3;

		// Token: 0x0400340D RID: 13325
		[Space(10f)]
		public Material overrideSkyboxEnter;

		// Token: 0x0400340E RID: 13326
		public Material overrideSkyboxExit;

		// Token: 0x0400340F RID: 13327
		[Space(10f)]
		public bool enableOverrideFog;

		// Token: 0x04003410 RID: 13328
		public bool useFogEnter = true;

		// Token: 0x04003411 RID: 13329
		public Color overrideFogColorEnter = Color.black;

		// Token: 0x04003412 RID: 13330
		public float overrideFogStartEnter;

		// Token: 0x04003413 RID: 13331
		public float overrideFogEndEnter = 300f;

		// Token: 0x04003414 RID: 13332
		public bool useFogExit = true;

		// Token: 0x04003415 RID: 13333
		public Color overrideFogColorExit = Color.black;

		// Token: 0x04003416 RID: 13334
		public float overrideFogStartExit;

		// Token: 0x04003417 RID: 13335
		public float overrideFogEndExit = 300f;

		// Token: 0x04003418 RID: 13336
		[HideInInspector]
		public RenderTexture fakeEnterTex;

		// Token: 0x04003419 RID: 13337
		[HideInInspector]
		public RenderTexture fakeExitTex;

		// Token: 0x0400341A RID: 13338
		public Matrix4x4 fakeVPMatrix;

		// Token: 0x0400341B RID: 13339
		private bool storeEnterThisFrame;

		// Token: 0x0400341C RID: 13340
		private bool storeExitThisFrame;

		// Token: 0x0400341D RID: 13341
		private int enterOnscreenIndex = -1;

		// Token: 0x0400341E RID: 13342
		private int exitOnscreenIndex = -1;

		// Token: 0x020006CD RID: 1741
		public struct PortalBurstData
		{
			// Token: 0x0400341F RID: 13343
			public unsafe Vector3* entryPos;

			// Token: 0x04003420 RID: 13344
			public unsafe Vector3* entryFwd;

			// Token: 0x04003421 RID: 13345
			public unsafe Vector3* exitPos;

			// Token: 0x04003422 RID: 13346
			public unsafe Vector3* exitFwd;

			// Token: 0x04003423 RID: 13347
			public unsafe Quaternion* entryRot;

			// Token: 0x04003424 RID: 13348
			public unsafe Quaternion* exitRot;

			// Token: 0x04003425 RID: 13349
			public float hW;

			// Token: 0x04003426 RID: 13350
			public float hH;

			// Token: 0x04003427 RID: 13351
			public bool infiniteRecursion;

			// Token: 0x04003428 RID: 13352
			public unsafe float4x4* portalScale;

			// Token: 0x04003429 RID: 13353
			public unsafe float4x4* portalScaleInv;

			// Token: 0x0400342A RID: 13354
			public unsafe float4x4* outEntryToWorld;

			// Token: 0x0400342B RID: 13355
			public unsafe float4x4* outEntryToLocal;

			// Token: 0x0400342C RID: 13356
			public unsafe float4x4* outExitToWorld;

			// Token: 0x0400342D RID: 13357
			public unsafe float4x4* outExitToLocal;

			// Token: 0x0400342E RID: 13358
			public unsafe float4x4* outTravel;

			// Token: 0x0400342F RID: 13359
			public unsafe float4x4* outTravelRev;

			// Token: 0x04003430 RID: 13360
			public unsafe float4* outEntryPlane;

			// Token: 0x04003431 RID: 13361
			public unsafe float4* outExitPlane;

			// Token: 0x04003432 RID: 13362
			public unsafe float3* enterVerts;

			// Token: 0x04003433 RID: 13363
			public unsafe float3* exitVerts;

			// Token: 0x04003434 RID: 13364
			public unsafe float4* enterVertsVec4;

			// Token: 0x04003435 RID: 13365
			public unsafe float4* exitVertsVec4;

			// Token: 0x04003436 RID: 13366
			public unsafe float4x4* entryBase;

			// Token: 0x04003437 RID: 13367
			public unsafe float4x4* exitBase;
		}

		// Token: 0x020006CE RID: 1742
		// (Invoke) Token: 0x060029FC RID: 10748
		internal unsafe delegate void UpdatePortalBurst_00002980$PostfixBurstDelegate([NoAlias] Portal.PortalBurstData* d);

		// Token: 0x020006CF RID: 1743
		internal static class UpdatePortalBurst_00002980$BurstDirectCall
		{
			// Token: 0x060029FF RID: 10751 RVA: 0x00138BBB File Offset: 0x00136DBB
			[BurstDiscard]
			private unsafe static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (Portal.UpdatePortalBurst_00002980$BurstDirectCall.Pointer == 0)
				{
					Portal.UpdatePortalBurst_00002980$BurstDirectCall.Pointer = BurstCompiler.GetILPPMethodFunctionPointer2(Portal.UpdatePortalBurst_00002980$BurstDirectCall.DeferredCompilation, methodof(Portal.UpdatePortalBurst$BurstManaged(Portal.PortalBurstData*)).MethodHandle, typeof(Portal.UpdatePortalBurst_00002980$PostfixBurstDelegate).TypeHandle);
				}
				A_0 = Portal.UpdatePortalBurst_00002980$BurstDirectCall.Pointer;
			}

			// Token: 0x06002A00 RID: 10752 RVA: 0x00138BE8 File Offset: 0x00136DE8
			private static IntPtr GetFunctionPointer()
			{
				IntPtr result = (IntPtr)0;
				Portal.UpdatePortalBurst_00002980$BurstDirectCall.GetFunctionPointerDiscard(ref result);
				return result;
			}

			// Token: 0x06002A01 RID: 10753 RVA: 0x00138C00 File Offset: 0x00136E00
			public unsafe static void Constructor()
			{
				Portal.UpdatePortalBurst_00002980$BurstDirectCall.DeferredCompilation = BurstCompiler.CompileILPPMethod2(methodof(Portal.UpdatePortalBurst(Portal.PortalBurstData*)).MethodHandle);
			}

			// Token: 0x06002A02 RID: 10754 RVA: 0x00004B1B File Offset: 0x00002D1B
			public static void Initialize()
			{
			}

			// Token: 0x06002A03 RID: 10755 RVA: 0x00138C11 File Offset: 0x00136E11
			// Note: this type is marked as 'beforefieldinit'.
			static UpdatePortalBurst_00002980$BurstDirectCall()
			{
				Portal.UpdatePortalBurst_00002980$BurstDirectCall.Constructor();
			}

			// Token: 0x06002A04 RID: 10756 RVA: 0x00138C18 File Offset: 0x00136E18
			public unsafe static void Invoke([NoAlias] Portal.PortalBurstData* d)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = Portal.UpdatePortalBurst_00002980$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						calli(System.Void(ULTRAKILL.Portal.Portal/PortalBurstData*), d, functionPointer);
						return;
					}
				}
				Portal.UpdatePortalBurst$BurstManaged(d);
			}

			// Token: 0x04003438 RID: 13368
			private static IntPtr Pointer;

			// Token: 0x04003439 RID: 13369
			private static IntPtr DeferredCompilation;
		}
	}
}
