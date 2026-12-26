using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using ULTRAKILL.Enemy;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Jobs;
using UnityEngine.LowLevel;

namespace ULTRAKILL.Portal
{
	// Token: 0x020006D6 RID: 1750
	[ConfigureSingleton(SingletonFlags.NoAutoInstance)]
	[RequireComponent(typeof(PortalRenderV2))]
	[DefaultExecutionOrder(999)]
	public class PortalManagerV2 : MonoSingleton<PortalManagerV2>
	{
		// Token: 0x1400000E RID: 14
		// (add) Token: 0x06002A39 RID: 10809 RVA: 0x0013967C File Offset: 0x0013787C
		// (remove) Token: 0x06002A3A RID: 10810 RVA: 0x001396B4 File Offset: 0x001378B4
		public event Action<Camera> RenderFrom;

		// Token: 0x170003DA RID: 986
		// (get) Token: 0x06002A3B RID: 10811 RVA: 0x001396E9 File Offset: 0x001378E9
		// (set) Token: 0x06002A3C RID: 10812 RVA: 0x001396F1 File Offset: 0x001378F1
		public PortalScene Scene { get; private set; }

		// Token: 0x170003DB RID: 987
		// (get) Token: 0x06002A3D RID: 10813 RVA: 0x001396FA File Offset: 0x001378FA
		// (set) Token: 0x06002A3E RID: 10814 RVA: 0x00139702 File Offset: 0x00137902
		public TargetTracker TargetTracker { get; private set; }

		// Token: 0x170003DC RID: 988
		// (get) Token: 0x06002A3F RID: 10815 RVA: 0x0013970B File Offset: 0x0013790B
		// (set) Token: 0x06002A40 RID: 10816 RVA: 0x00139713 File Offset: 0x00137913
		public PortalNavigation Navigation { get; private set; }

		// Token: 0x170003DD RID: 989
		// (get) Token: 0x06002A41 RID: 10817 RVA: 0x0013971C File Offset: 0x0013791C
		// (set) Token: 0x06002A42 RID: 10818 RVA: 0x00139724 File Offset: 0x00137924
		public PortalParticles Particles { get; private set; }

		// Token: 0x170003DE RID: 990
		// (get) Token: 0x06002A43 RID: 10819 RVA: 0x0013972D File Offset: 0x0013792D
		public int portalCount
		{
			get
			{
				return this.portalComponents.Count;
			}
		}

		// Token: 0x06002A44 RID: 10820 RVA: 0x0013973A File Offset: 0x0013793A
		public void Reset()
		{
			this.lastTravellerPositions.Clear();
		}

		// Token: 0x06002A45 RID: 10821 RVA: 0x00139748 File Offset: 0x00137948
		private void OnDisable()
		{
			JobHandle.CompleteAll(this.jobHandles.AsArray());
			this.jobHandles.Clear();
			this.parTransformAccess.Dispose();
			this.parTargetTransformAccess.Dispose();
			Debug.Log("Disposing");
			this.TargetTracker.Dispose();
			this.Scene.Dispose();
			this.Particles.Dispose();
			PostProcessV2_Handler instance = MonoSingleton<PostProcessV2_Handler>.Instance;
			if (instance != null)
			{
				PostProcessV2_Handler postProcessV2_Handler = instance;
				postProcessV2_Handler.onReinitialize = (Action<bool>)Delegate.Remove(postProcessV2_Handler.onReinitialize, new Action<bool>(this.Reinitialize));
			}
			Camera.onPreRender = (Camera.CameraCallback)Delegate.Remove(Camera.onPreRender, new Camera.CameraCallback(this.OnPreRenderCallback));
			this.jobHandles.Dispose();
		}

		// Token: 0x06002A46 RID: 10822 RVA: 0x00139810 File Offset: 0x00137A10
		public void AddTraveller(IPortalTraveller traveller, CancellationToken token)
		{
			this.travellers.Add(traveller);
			this.lastTravellerPositions[traveller.id] = traveller.travellerPosition;
			token.Register(delegate()
			{
				this.RemoveTraveller(traveller);
			});
		}

		// Token: 0x06002A47 RID: 10823 RVA: 0x00139877 File Offset: 0x00137A77
		public void AddPlayer(IPortalTraveller traveller)
		{
			this.playerTraveller = traveller;
		}

		// Token: 0x06002A48 RID: 10824 RVA: 0x00139880 File Offset: 0x00137A80
		public void RemoveTraveller(IPortalTraveller traveller)
		{
			this.travellers.Remove(traveller);
		}

		// Token: 0x06002A49 RID: 10825 RVA: 0x0013988F File Offset: 0x00137A8F
		public void UpdateTraveller(IPortalTraveller traveller)
		{
			this.lastTravellerPositions[traveller.id] = traveller.travellerPosition;
		}

		// Token: 0x06002A4A RID: 10826 RVA: 0x001398A8 File Offset: 0x00137AA8
		public void AddTransformAccessPair(Transform clone, Transform target)
		{
			if (clone == null || target == null || !base.enabled)
			{
				return;
			}
			int length = this.parTransformAccess.length;
			this.parTransformAccess.Add(clone);
			this.parTransforms[length] = clone;
			this.parTransformKeys[clone] = length;
			this.parTargetTransformAccess.Add(target);
			this.parTargetTransforms[length] = clone;
			this.parTargetTransformKeys[clone] = length;
		}

		// Token: 0x06002A4B RID: 10827 RVA: 0x00139920 File Offset: 0x00137B20
		public void RemoveTransformAccessPair(Transform clone)
		{
			if (!base.enabled)
			{
				return;
			}
			int num;
			if (this.parTransformKeys.TryGetValue(clone, out num))
			{
				Transform transform = this.parTransforms[this.parTransformAccess.length - 1];
				this.parTransforms[num] = transform;
				this.parTransforms[this.parTransformAccess.length - 1] = null;
				this.parTransformKeys[transform] = num;
				this.parTransformAccess.RemoveAtSwapBack(num);
				this.parTransformKeys.Remove(clone);
			}
			int num2;
			if (this.parTargetTransformKeys.TryGetValue(clone, out num2))
			{
				Transform transform2 = this.parTargetTransforms[this.parTargetTransformAccess.length - 1];
				this.parTargetTransforms[num2] = transform2;
				this.parTargetTransforms[this.parTargetTransformAccess.length - 1] = null;
				this.parTargetTransformKeys[transform2] = num2;
				this.parTargetTransformAccess.RemoveAtSwapBack(num2);
				this.parTargetTransformKeys.Remove(clone);
			}
		}

		// Token: 0x06002A4C RID: 10828 RVA: 0x00139A08 File Offset: 0x00137C08
		private void TraverseAndCallBack(in IPortalTraveller traveller, in PortalTravelDetails details)
		{
			Object @object = traveller as Object;
			if (@object != null && !@object)
			{
				Debug.LogWarning("Travel called on destroyed traveller");
				return;
			}
			if (details.blocked)
			{
				traveller.OnTeleportBlocked(details);
				return;
			}
			bool? flag = traveller.OnTravel(details);
			if (flag != null)
			{
				if (flag.Value)
				{
					this.TravellerCallback(traveller, details);
					return;
				}
				traveller.OnTeleportBlocked(details);
			}
		}

		// Token: 0x06002A4D RID: 10829 RVA: 0x00139A80 File Offset: 0x00137C80
		public void TravellerCallback(in IPortalTraveller traveller, in PortalTravelDetails details)
		{
			PortalHandleSequence portalSequence = details.portalSequence;
			for (int i = 0; i < portalSequence.Count; i++)
			{
				PortalHandle portalHandle = portalSequence[i];
				PortalSide side = portalHandle.side;
				UnityEventPortalTravel unityEventPortalTravel = this.Scene.GetPortalObject(portalHandle).onTravel(side);
				if (unityEventPortalTravel != null)
				{
					unityEventPortalTravel.Invoke(traveller, details);
				}
			}
			Action<IPortalTraveller, PortalTravelDetails> onTargetTravelled = this.OnTargetTravelled;
			if (onTargetTravelled == null)
			{
				return;
			}
			onTargetTravelled(traveller, details);
		}

		// Token: 0x06002A4E RID: 10830 RVA: 0x00139AF4 File Offset: 0x00137CF4
		private void Update()
		{
			JobHandle.CompleteAll(this.jobHandles.AsArray());
			this.jobHandles.Clear();
			if (this.portalComponents.Count > 0)
			{
				PlayerTracker instance = MonoSingleton<PlayerTracker>.Instance;
				if (instance && instance.playerType == PlayerType.Platformer)
				{
					instance.ChangeToFPS();
					MonoSingleton<CheatsManager>.Instance.DisableCheat("ultrakill.clash-mode");
				}
			}
			this.TargetTracker.outputVisionHandle.Complete();
			this.TargetTracker.calculateTargetDataHandle.Complete();
			VirtualAudioManager virtualAudioManager;
			if (MonoSingleton<VirtualAudioManager>.TryGetInstance(out virtualAudioManager))
			{
				if (this.portalComponents.Count == 0)
				{
					virtualAudioManager.enabled = false;
				}
				else
				{
					virtualAudioManager.enabled = true;
				}
			}
			this.Scene.Sync(this.portalComponents);
			JobHandle.ScheduleBatchedJobs();
			this.TargetTracker.UpdateData();
			this.Navigation.Sync(this.Scene);
			this.portalCamera.cullingMask = this.mainCamera.cullingMask;
			this.portalCamera.clearFlags = this.mainCamera.clearFlags;
		}

		// Token: 0x06002A4F RID: 10831 RVA: 0x00139BFA File Offset: 0x00137DFA
		private void OnParticleUpdateJobScheduled()
		{
			this.Particles.ScheduleJobs(ref this.jobHandles);
		}

		// Token: 0x06002A50 RID: 10832 RVA: 0x00139C10 File Offset: 0x00137E10
		private void FixedUpdate()
		{
			foreach (Portal portal in this.portalComponents)
			{
			}
			JobHandle.CompleteAll(this.jobHandles.AsArray());
			this.jobHandles.Clear();
			this.Scene.nativeScene.Recalculate(this.portalComponents);
			this.CheckTravellerTraversals(this.travellerTraversals);
			Span<ValueTuple<IPortalTraveller, PortalTravelDetails>> span = CollectionsMarshal.AsSpan<ValueTuple<IPortalTraveller, PortalTravelDetails>>(this.travellerTraversals);
			for (int i = 0; i < span.Length; i++)
			{
				ref ValueTuple<IPortalTraveller, PortalTravelDetails> ptr = ref span[i];
				this.TraverseAndCallBack(ptr.Item1, ptr.Item2);
			}
			ValueTuple<IPortalTraveller, PortalTravelDetails> valueTuple;
			if (this.CheckPlayerTraversals(out valueTuple))
			{
				this.TraverseAndCallBack(valueTuple.Item1, valueTuple.Item2);
			}
			this.lastTravellerPositions.Clear();
			this.lastTravellerPositions[this.playerTraveller.id] = this.playerTraveller.travellerPosition;
			foreach (IPortalTraveller portalTraveller in this.travellers)
			{
				this.lastTravellerPositions.Add(portalTraveller.id, portalTraveller.travellerPosition);
			}
		}

		// Token: 0x06002A51 RID: 10833 RVA: 0x00139D78 File Offset: 0x00137F78
		private void OnEnable()
		{
			ushort maxValue = ushort.MaxValue;
			this.parTransformAccess = new TransformAccessArray((int)maxValue, -1);
			this.parTransforms = new Transform[(int)maxValue];
			this.parTargetTransformAccess = new TransformAccessArray((int)maxValue, -1);
			this.parTargetTransforms = new Transform[(int)maxValue];
			this.jobHandles = new NativeList<JobHandle>(Allocator.Persistent);
			this.Scene = new PortalScene();
			this.TargetTracker = new TargetTracker();
			this.Navigation = new PortalNavigation();
			this.Particles = new PortalParticles();
			this.Particles.Initialize(this.Scene);
			this.TargetTracker.SetScene(this.Scene);
			this.render = base.GetComponent<PortalRenderV2>();
			PostProcessV2_Handler instance = MonoSingleton<PostProcessV2_Handler>.Instance;
			instance.onReinitialize = (Action<bool>)Delegate.Combine(instance.onReinitialize, new Action<bool>(this.Reinitialize));
			this.empty_lm = default(LayerMask);
			this.Update();
		}

		// Token: 0x06002A52 RID: 10834 RVA: 0x00139E60 File Offset: 0x00138060
		private void LateUpdate()
		{
			JobHandle.CompleteAll(this.jobHandles.AsArray());
			this.jobHandles.Clear();
			this.Navigation.RemoveQueuedLinks(this.Scene);
			NewMovement newMovement = this.playerTraveller as NewMovement;
			ValueTuple<IPortalTraveller, PortalTravelDetails> valueTuple;
			if (newMovement != null && Time.frameCount != newMovement.lastTraversalFrame && this.CheckPlayerTraversals(out valueTuple))
			{
				this.TraverseAndCallBack(valueTuple.Item1, valueTuple.Item2);
				this.lastTravellerPositions[this.playerTraveller.id] = this.playerTraveller.travellerPosition;
			}
			this.UpdatePortalAwareRenderers();
			if (!this.initialized)
			{
				return;
			}
			this.render.Setup(this.Scene, this.mainCamera, this.portalCamera);
		}

		// Token: 0x06002A53 RID: 10835 RVA: 0x00139F20 File Offset: 0x00138120
		private void UpdatePortalAwareRenderers()
		{
			if (this.parTransformAccess.length <= 0 || this.parTargetTransformAccess.length <= 0)
			{
				return;
			}
			if (this.parTransformAccess.length != this.parTargetTransformAccess.length)
			{
				Debug.LogError(string.Format("Transform access array lengths are not the same! {0} != {1}", this.parTransformAccess.length, this.parTargetTransformAccess.length));
				return;
			}
			NativeArray<PortalManagerV2.TransformData> transformData = new NativeArray<PortalManagerV2.TransformData>(this.parTransformAccess.length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
			PortalManagerV2.CopyTransformsJob copyTransformsJob = new PortalManagerV2.CopyTransformsJob
			{
				TransformData = transformData
			};
			JobHandle dependsOn = ref copyTransformsJob.ScheduleReadOnlyByRef(this.parTargetTransformAccess, 16, default(JobHandle));
			PortalManagerV2.ApplyTransformsJob applyTransformsJob = new PortalManagerV2.ApplyTransformsJob
			{
				TransformData = transformData
			};
			ref applyTransformsJob.ScheduleByRef(this.parTransformAccess, dependsOn).Complete();
			transformData.Dispose();
		}

		// Token: 0x06002A54 RID: 10836 RVA: 0x0013A004 File Offset: 0x00138204
		private void CheckTravellerTraversals(List<ValueTuple<IPortalTraveller, PortalTravelDetails>> traversalCallbacks)
		{
			if (!this.Scene.nativeScene.valid || this.Scene.nativeScene.portals.Length == 0)
			{
				return;
			}
			traversalCallbacks.Clear();
			int count = this.travellers.Count;
			for (int i = 0; i < count; i++)
			{
				try
				{
					IPortalTraveller portalTraveller = this.travellers[i];
					Vector3 start;
					if (this.lastTravellerPositions.TryGetValue(portalTraveller.id, out start))
					{
						PortalHandle portalHandle;
						Vector3 vector;
						float num;
						if (this.Scene.FindPortalBetween(start, portalTraveller.travellerPosition, out portalHandle, out vector, out num, false))
						{
							PortalTravellerFlags portalTravellerFlags = portalTraveller.travellerType.ToFlags();
							Portal portalObject = this.Scene.GetPortalObject(portalHandle);
							PortalTravellerFlags travelFlags = portalObject.GetTravelFlags(portalHandle.side);
							bool flag = travelFlags.HasFlag(portalTravellerFlags);
							PortalHandleSequence portalSequence = new PortalHandleSequence(new PortalHandle[]
							{
								portalHandle
							});
							if (flag)
							{
								Matrix4x4 travelMatrix = this.Scene.GetTravelMatrix(portalHandle);
								Vector3 vector2 = travelMatrix.MultiplyPoint3x4(vector);
								Vector3 direction = travelMatrix.MultiplyPoint3x4(portalTraveller.travellerPosition) - vector2;
								PhysicsCastResult physicsCastResult;
								Vector3 vector3;
								PortalTraversalV2[] array;
								PortalPhysicsV2.ProjectThroughPortals(vector2, direction, this.empty_lm, out physicsCastResult, out vector3, out array);
								for (int j = 0; j < array.Length; j++)
								{
									PortalHandle portalHandle2 = array[j].portalHandle;
									if (!this.Scene.GetPortalObject(portalHandle2).GetTravelFlags(array[j].portalHandle.side).HasFlag(portalTravellerFlags))
									{
										flag = false;
										break;
									}
								}
								if (flag)
								{
									if (array.Length != 0)
									{
										portalSequence = PortalHandleSequence.Prepend(portalHandle, array);
										travelMatrix = this.Scene.GetTravelMatrix(portalSequence);
									}
									PortalTravelDetails item = PortalTravelDetails.WithInteresction(portalSequence, array, travelMatrix, vector);
									traversalCallbacks.Add(new ValueTuple<IPortalTraveller, PortalTravelDetails>(portalTraveller, item));
									goto IL_215;
								}
							}
							if (!flag && !portalObject.passThroughNonTraversals)
							{
								PortalTravelDetails item2 = PortalTravelDetails.WithInteresction(portalSequence, Array.Empty<PortalTraversalV2>(), Matrix4x4.identity, vector);
								item2.blocked = true;
								traversalCallbacks.Add(new ValueTuple<IPortalTraveller, PortalTravelDetails>(portalTraveller, item2));
							}
						}
					}
				}
				catch (Exception exception)
				{
					Debug.LogException(exception);
				}
				IL_215:;
			}
		}

		// Token: 0x06002A55 RID: 10837 RVA: 0x0013A250 File Offset: 0x00138450
		private bool CheckPlayerTraversals([TupleElementNames(new string[]
		{
			"traveller",
			"details"
		})] out ValueTuple<IPortalTraveller, PortalTravelDetails> result)
		{
			IPortalTraveller portalTraveller = this.playerTraveller;
			if (portalTraveller != null)
			{
				Vector3 lastPos;
				if (!this.lastTravellerPositions.TryGetValue(portalTraveller.id, out lastPos))
				{
					result = default(ValueTuple<IPortalTraveller, PortalTravelDetails>);
					result.Item2.blocked = false;
					return false;
				}
				PortalHandle portalHandle;
				Vector3 vector;
				if (this.Scene.FindCrossedPortal(lastPos, portalTraveller.travellerPosition, out portalHandle, out vector))
				{
					PortalTravellerFlags portalTravellerFlags = portalTraveller.travellerType.ToFlags();
					Portal portalObject = this.Scene.GetPortalObject(portalHandle);
					PortalTravellerFlags travelFlags = portalObject.GetTravelFlags(portalHandle.side);
					bool flag = travelFlags.HasFlag(portalTravellerFlags);
					PortalHandleSequence portalSequence = new PortalHandleSequence(new PortalHandle[]
					{
						portalHandle
					});
					if (flag)
					{
						Matrix4x4 travelMatrix = this.Scene.GetTravelMatrix(portalHandle);
						Vector3 vector2 = travelMatrix.MultiplyPoint3x4(vector);
						Vector3 direction = travelMatrix.MultiplyPoint3x4(portalTraveller.travellerPosition) - vector2;
						PhysicsCastResult physicsCastResult;
						Vector3 vector3;
						PortalTraversalV2[] array;
						PortalPhysicsV2.ProjectThroughPortals(vector2, direction, this.empty_lm, out physicsCastResult, out vector3, out array);
						for (int i = 0; i < array.Length; i++)
						{
							PortalHandle portalHandle2 = array[i].portalHandle;
							if (!this.Scene.GetPortalObject(portalHandle2).GetTravelFlags(array[i].portalHandle.side).HasFlag(portalTravellerFlags))
							{
								flag = false;
								break;
							}
						}
						if (flag)
						{
							if (array.Length != 0)
							{
								portalSequence = PortalHandleSequence.Prepend(portalHandle, array);
								travelMatrix = this.Scene.GetTravelMatrix(portalSequence);
							}
							result.Item1 = portalTraveller;
							result.Item2 = PortalTravelDetails.WithInteresction(portalSequence, array, travelMatrix, vector);
							return true;
						}
					}
					if (!flag && !portalObject.passThroughNonTraversals)
					{
						result.Item1 = portalTraveller;
						result.Item2 = PortalTravelDetails.WithInteresction(portalSequence, Array.Empty<PortalTraversalV2>(), Matrix4x4.identity, vector);
						result.Item2.blocked = true;
						return true;
					}
				}
			}
			result = default(ValueTuple<IPortalTraveller, PortalTravelDetails>);
			return false;
		}

		// Token: 0x06002A56 RID: 10838 RVA: 0x0013A434 File Offset: 0x00138634
		private void OnPreRenderCallback(Camera cam)
		{
			PostProcessV2_Handler instance = MonoSingleton<PostProcessV2_Handler>.Instance;
			if (instance == null)
			{
				Camera.onPreRender = (Camera.CameraCallback)Delegate.Remove(Camera.onPreRender, new Camera.CameraCallback(this.OnPreRenderCallback));
				return;
			}
			if (cam == instance.mainCam)
			{
				if (MonoSingleton<PortalManagerV2>.Instance == null)
				{
					Camera.onPreRender = (Camera.CameraCallback)Delegate.Remove(Camera.onPreRender, new Camera.CameraCallback(this.OnPreRenderCallback));
					return;
				}
				this.render.Render(cam);
				Shader.SetGlobalVector("_PortalClipPlane", new Vector4(0f, 0f, 0f, 0f));
				instance.RenderSkyboxes();
			}
			Action<Camera> renderFrom = this.RenderFrom;
			if (renderFrom == null)
			{
				return;
			}
			renderFrom(cam);
		}

		// Token: 0x06002A57 RID: 10839 RVA: 0x0013A4F3 File Offset: 0x001386F3
		private void Reinitialize(bool resize)
		{
			this.initialized = true;
		}

		// Token: 0x06002A58 RID: 10840 RVA: 0x0013A4FC File Offset: 0x001386FC
		internal void InitCam()
		{
			Camera.onPreRender = (Camera.CameraCallback)Delegate.Combine(Camera.onPreRender, new Camera.CameraCallback(this.OnPreRenderCallback));
		}

		// Token: 0x06002A59 RID: 10841 RVA: 0x0013A51E File Offset: 0x0013871E
		public void AddPortal(Portal portal)
		{
			if (this.portalComponents.Contains(portal))
			{
				return;
			}
			this.portalComponents.Add(portal);
		}

		// Token: 0x06002A5A RID: 10842 RVA: 0x0013A53B File Offset: 0x0013873B
		internal void SetPortalOcclusion(bool enabled)
		{
			this.render.SetPortalOcclusion(enabled);
		}

		// Token: 0x0400344D RID: 13389
		public int maxRecursions = 3;

		// Token: 0x0400344E RID: 13390
		public Camera mainCamera;

		// Token: 0x0400344F RID: 13391
		public Camera portalCamera;

		// Token: 0x04003450 RID: 13392
		[HideInInspector]
		public PortalRenderV2 render;

		// Token: 0x04003455 RID: 13397
		public Action<IPortalTraveller, PortalTravelDetails> OnTargetTravelled;

		// Token: 0x04003456 RID: 13398
		private LayerMask empty_lm;

		// Token: 0x04003457 RID: 13399
		private TransformAccessArray portalTransformAccess;

		// Token: 0x04003458 RID: 13400
		private List<IPortalTraveller> travellers = new List<IPortalTraveller>();

		// Token: 0x04003459 RID: 13401
		private Dictionary<int, Vector3> lastTravellerPositions = new Dictionary<int, Vector3>();

		// Token: 0x0400345A RID: 13402
		private List<Portal> portalComponents = new List<Portal>();

		// Token: 0x0400345B RID: 13403
		private readonly Dictionary<Transform, int> parTransformKeys = new Dictionary<Transform, int>();

		// Token: 0x0400345C RID: 13404
		private readonly Dictionary<Transform, int> parTargetTransformKeys = new Dictionary<Transform, int>();

		// Token: 0x0400345D RID: 13405
		private TransformAccessArray parTransformAccess;

		// Token: 0x0400345E RID: 13406
		private TransformAccessArray parTargetTransformAccess;

		// Token: 0x0400345F RID: 13407
		private Transform[] parTransforms;

		// Token: 0x04003460 RID: 13408
		private Transform[] parTargetTransforms;

		// Token: 0x04003461 RID: 13409
		private IPortalTraveller playerTraveller;

		// Token: 0x04003462 RID: 13410
		public List<PortalAwareParticleSystem> systems = new List<PortalAwareParticleSystem>();

		// Token: 0x04003463 RID: 13411
		public NativeList<JobHandle> jobHandles;

		// Token: 0x04003464 RID: 13412
		public NativeList<RaycastCommand> commands;

		// Token: 0x04003465 RID: 13413
		[TupleElementNames(new string[]
		{
			"traveller",
			"details"
		})]
		private List<ValueTuple<IPortalTraveller, PortalTravelDetails>> travellerTraversals = new List<ValueTuple<IPortalTraveller, PortalTravelDetails>>();

		// Token: 0x04003466 RID: 13414
		private bool initialized;

		// Token: 0x020006D7 RID: 1751
		// (Invoke) Token: 0x06002A5D RID: 10845
		public delegate void TravelCallback(in PortalTravelDetails details);

		// Token: 0x020006D8 RID: 1752
		public static class PrintDefaultPlayerLoop
		{
			// Token: 0x06002A60 RID: 10848 RVA: 0x0013A5B4 File Offset: 0x001387B4
			[RuntimeInitializeOnLoadMethod]
			private static void AppStart()
			{
				StringBuilder stringBuilder = new StringBuilder();
				PortalManagerV2.PrintDefaultPlayerLoop.RecursivePlayerLoopPrint(PlayerLoop.GetDefaultPlayerLoop(), stringBuilder, 0);
				Debug.Log(stringBuilder.ToString());
			}

			// Token: 0x06002A61 RID: 10849 RVA: 0x0013A5E0 File Offset: 0x001387E0
			private static void RecursivePlayerLoopPrint(PlayerLoopSystem playerLoopSystem, StringBuilder sb, int depth)
			{
				if (depth == 0)
				{
					sb.AppendLine("ROOT NODE");
				}
				else if (playerLoopSystem.type != null)
				{
					for (int i = 0; i < depth; i++)
					{
						sb.Append("\t");
					}
					sb.AppendLine(playerLoopSystem.type.Name);
				}
				if (playerLoopSystem.subSystemList != null)
				{
					depth++;
					PlayerLoopSystem[] subSystemList = playerLoopSystem.subSystemList;
					for (int j = 0; j < subSystemList.Length; j++)
					{
						PortalManagerV2.PrintDefaultPlayerLoop.RecursivePlayerLoopPrint(subSystemList[j], sb, depth);
					}
					depth--;
				}
			}
		}

		// Token: 0x020006D9 RID: 1753
		[BurstCompile]
		private struct CopyTransformsJob : IJobParallelForTransform
		{
			// Token: 0x06002A62 RID: 10850 RVA: 0x0013A66C File Offset: 0x0013886C
			public void Execute(int index, TransformAccess transform)
			{
				PortalManagerV2.TransformData value;
				if (!transform.isValid)
				{
					value = new PortalManagerV2.TransformData
					{
						Position = default(float3),
						Rotation = quaternion.identity,
						Valid = false
					};
					this.TransformData[index] = value;
					return;
				}
				Vector3 v;
				Quaternion q;
				transform.GetPositionAndRotation(out v, out q);
				value = new PortalManagerV2.TransformData
				{
					Position = v,
					Rotation = q,
					Valid = true
				};
				this.TransformData[index] = value;
			}

			// Token: 0x04003467 RID: 13415
			[WriteOnly]
			public NativeArray<PortalManagerV2.TransformData> TransformData;
		}

		// Token: 0x020006DA RID: 1754
		[BurstCompile]
		private struct ApplyTransformsJob : IJobParallelForTransform
		{
			// Token: 0x06002A63 RID: 10851 RVA: 0x0013A6FC File Offset: 0x001388FC
			public void Execute(int index, TransformAccess transform)
			{
				if (!transform.isValid)
				{
					return;
				}
				PortalManagerV2.TransformData transformData = this.TransformData[index];
				if (!transformData.Valid || !transform.isValid)
				{
					return;
				}
				transform.SetLocalPositionAndRotation(transformData.Position, transformData.Rotation);
			}

			// Token: 0x04003468 RID: 13416
			[ReadOnly]
			public NativeArray<PortalManagerV2.TransformData> TransformData;
		}

		// Token: 0x020006DB RID: 1755
		private struct TransformData
		{
			// Token: 0x04003469 RID: 13417
			public float3 Position;

			// Token: 0x0400346A RID: 13418
			public quaternion Rotation;

			// Token: 0x0400346B RID: 13419
			public bool Valid;
		}
	}
}
