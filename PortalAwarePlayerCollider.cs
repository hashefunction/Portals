using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using ULTRAKILL.Portal.Native;
using Unity.Collections;
using Unity.Mathematics;
using Unity.Mathematics.Geometry;
using UnityEngine;

namespace ULTRAKILL.Portal
{
	// Token: 0x02000716 RID: 1814
	[DefaultExecutionOrder(1000)]
	public class PortalAwarePlayerCollider : MonoBehaviour
	{
		// Token: 0x06002B82 RID: 11138 RVA: 0x00141D66 File Offset: 0x0013FF66
		public void IgnorePortalHandle(PortalHandle handle)
		{
			this.portalsToIgnore.Add(handle);
			this.portalsToIgnore.Add(handle.Reverse());
		}

		// Token: 0x06002B83 RID: 11139 RVA: 0x00141D88 File Offset: 0x0013FF88
		public bool TryGetCrossingPortal(Vector3 from, Vector3 to, out PortalHandle handle, out Vector3 intersection, out Vector3 portalNormal)
		{
			foreach (ValueTuple<PortalHandle, UnityEngine.Plane> valueTuple in this.activePortals)
			{
				PortalHandle item = valueTuple.Item1;
				UnityEngine.Plane item2 = valueTuple.Item2;
				if (item2.GetSide(from) != item2.GetSide(to))
				{
					handle = item;
					Ray ray = new Ray(from, to - from);
					float distance;
					if (item2.Raycast(ray, out distance))
					{
						intersection = ray.GetPoint(distance);
					}
					else
					{
						intersection = Vector3.Lerp(from, to, 0.5f);
					}
					portalNormal = (item2.GetSide(to) ? item2.normal : (-item2.normal));
					return true;
				}
			}
			handle = default(PortalHandle);
			intersection = default(Vector3);
			portalNormal = default(Vector3);
			return false;
		}

		// Token: 0x06002B84 RID: 11140 RVA: 0x00141E88 File Offset: 0x00140088
		private unsafe void FixedUpdate()
		{
			int intersectingPortalHandles = this.GetIntersectingPortalHandles(PortalAwarePlayerCollider.reusablePortalHandles);
			this.activePortals.Clear();
			if (this.rb.isKinematic || intersectingPortalHandles == 0)
			{
				this.DeactivateClones();
				this.portalsToIgnore.Clear();
				return;
			}
			for (int i = 0; i < this.clones.Count; i++)
			{
				PortalAwarePlayerCollider.Clone clone = this.clones[i];
				clone.WasActive = clone.GameObject.activeSelf;
			}
			this.EnsureClones(intersectingPortalHandles);
			NativePortalScene nativePortalScene = MonoSingleton<PortalManagerV2>.Instance.Scene.nativeScene;
			int count = this.clones.Count;
			float fixedDeltaTime = Time.fixedDeltaTime;
			NewMovement instance = MonoSingleton<NewMovement>.Instance;
			Transform transform = instance.transform;
			Vector3 up = transform.up;
			Matrix4x4 localToWorldMatrix = transform.localToWorldMatrix;
			Vector3 vector;
			Quaternion rhs;
			transform.GetPositionAndRotation(out vector, out rhs);
			for (int j = 0; j < count; j++)
			{
				PortalAwarePlayerCollider.Clone clone2 = this.clones[j];
				if (clone2 != null && clone2.GameObject.activeSelf)
				{
					PortalHandle portalHandle = PortalAwarePlayerCollider.reusablePortalHandles[j];
					if (this.portalsToIgnore.Contains(portalHandle))
					{
						this.DeactivateClone(clone2);
					}
					else
					{
						NativePortal nativePortal = *nativePortalScene.LookupPortal(portalHandle);
						ref Unity.Mathematics.Geometry.Plane ptr = ref nativePortal.plane;
						Unity.Mathematics.Geometry.Plane plane = ptr;
						float num = plane.SignedDistanceToPoint(vector);
						if (num > 0f)
						{
							Vector3 velocity = this.rb.velocity;
							plane = ptr;
							float num2 = -Vector3.Dot(velocity, plane.Normal);
							float num3 = this.targetCollider.radius + Mathf.Max(num2 * fixedDeltaTime * 2f, 0f);
							if (num > num3)
							{
								this.DeactivateClone(clone2);
								goto IL_62E;
							}
						}
						PortalHandle portalHandle2 = portalHandle.Reverse();
						NativePortal nativePortal2 = *nativePortalScene.LookupPortal(portalHandle2);
						Matrix4x4 travelMatrixManaged = nativePortal.travelMatrixManaged;
						Matrix4x4 travelMatrixManaged2 = nativePortal2.travelMatrixManaged;
						List<ValueTuple<PortalHandle, UnityEngine.Plane>> list = this.activePortals;
						PortalHandle item = portalHandle;
						plane = ptr;
						Vector3 inNormal = plane.Normal;
						plane = ptr;
						list.Add(new ValueTuple<PortalHandle, UnityEngine.Plane>(item, new UnityEngine.Plane(inNormal, plane.Distance)));
						Vector3 normalized = travelMatrixManaged.MultiplyVector(this.rb.velocity).normalized;
						float magnitude = this.rb.velocity.magnitude;
						Quaternion quaternion = travelMatrixManaged.rotation * rhs;
						Vector3 normalized2 = travelMatrixManaged.MultiplyVector(up).normalized;
						Vector3 vector2 = travelMatrixManaged.MultiplyPoint3x4(instance.cc.cam.transform.position) - travelMatrixManaged.MultiplyVector(instance.cc.cam.transform.position - vector);
						Matrix4x4 matrix4x = Matrix4x4.TRS(vector2, quaternion, Vector3.one);
						float d = this.targetCollider.height * 0.45f - this.targetCollider.radius;
						Vector3 a = vector2 - normalized2 * d;
						Vector3 vector3 = vector2 + normalized2 * d;
						Vector3 point = a + matrix4x.MultiplyVector(this.targetCollider.center);
						vector3 += matrix4x.MultiplyVector(this.targetCollider.center);
						int num4 = Physics.CapsuleCastNonAlloc(point, vector3, this.targetCollider.radius, normalized, this.reusableHits, magnitude * fixedDeltaTime, this.blockerLayerMask, QueryTriggerInteraction.Ignore);
						ref Unity.Mathematics.Geometry.Plane ptr2 = ref nativePortal2.plane;
						for (int k = 0; k < num4; k++)
						{
							ref RaycastHit ptr3 = ref this.reusableHits[k];
							if (!this.climbStep.TryClimb(vector2, ptr3, ref travelMatrixManaged, false))
							{
								if (ptr3.distance == 0f)
								{
									Vector3 b = this.rb.velocity * fixedDeltaTime;
									Vector3 v = this.rb.position + b;
									Vector3 velocity2 = this.rb.velocity;
									plane = ptr;
									if (Vector3.Dot(velocity2, plane.Normal) > 0f)
									{
										plane = ptr;
										if (plane.SignedDistanceToPoint(v) + this.targetCollider.radius > 0f)
										{
											Rigidbody rigidbody = this.rb;
											Vector3 velocity3 = this.rb.velocity;
											plane = ptr;
											rigidbody.velocity = Vector3.ProjectOnPlane(velocity3, plane.Normal);
										}
									}
								}
								else
								{
									plane = ptr2;
									if (plane.SignedDistanceToPoint(ptr3.point) <= 0f && Vector3.Dot(ptr3.normal, normalized2) < 0.8f)
									{
										Vector3 planeNormal = travelMatrixManaged2.MultiplyVector(ptr3.normal);
										this.rb.velocity = Vector3.ProjectOnPlane(this.rb.velocity, planeNormal);
									}
								}
							}
						}
						if (!clone2.WasActive)
						{
							clone2.Transform.SetPositionAndRotation(vector2, quaternion);
						}
						else
						{
							Vector3 velocity4 = travelMatrixManaged.MultiplyVector(this.rb.velocity);
							clone2.Rigidbody.Move(vector2, quaternion);
							clone2.Rigidbody.velocity = velocity4;
						}
						this.ApplyCapsuleColliderProperties(clone2.Collider);
						int instanceID = clone2.Collider.GetInstanceID();
						this.colliderTravelMatrices[instanceID] = travelMatrixManaged;
						ConcurrentDictionary<int, UnityEngine.Plane> concurrentDictionary = this.colliderPortalPlanes;
						int key = instanceID;
						plane = ptr;
						Vector3 inNormal2 = plane.Normal;
						plane = ptr;
						concurrentDictionary[key] = new UnityEngine.Plane(inNormal2, plane.Distance);
						clone2.ColliderClone.TravelMatrix = travelMatrixManaged2;
						PortalAwarePlayerColliderClone colliderClone = clone2.ColliderClone;
						plane = ptr2;
						Vector3 inNormal3 = plane.Normal;
						plane = ptr2;
						colliderClone.PortalPlane = new UnityEngine.Plane(inNormal3, plane.Distance);
						clone2.WallCheck.portalTravelMatrix = new Matrix4x4?(travelMatrixManaged2);
						clone2.ClimbStep.portalTravelMatrix = new Matrix4x4?(travelMatrixManaged2);
						GroundCheck groundCheck = clone2.GroundCheck;
						plane = ptr2;
						Vector3 inNormal4 = plane.Normal;
						plane = ptr2;
						groundCheck.PortalPlane = new UnityEngine.Plane?(new UnityEngine.Plane(inNormal4, plane.Distance));
					}
				}
				IL_62E:;
			}
			this.portalsToIgnore.Clear();
		}

		// Token: 0x06002B85 RID: 11141 RVA: 0x001424DC File Offset: 0x001406DC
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
				PortalAwarePlayerCollider.Clone clone = this.clones[j];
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

		// Token: 0x06002B86 RID: 11142 RVA: 0x00142548 File Offset: 0x00140748
		private int GetIntersectingPortalHandles(List<PortalHandle> handles)
		{
			if (handles == null)
			{
				throw new ArgumentNullException("handles");
			}
			this.portalHashCodes.Clear();
			handles.Clear();
			PortalManagerV2 portalManagerV;
			if (!MonoSingleton<PortalManagerV2>.TryGetInstance(out portalManagerV))
			{
				return 0;
			}
			PortalScene scene = portalManagerV.Scene;
			Bounds bounds = this.targetCollider.bounds;
			Vector3 b = this.rb.velocity * Time.deltaTime;
			Bounds bounds2 = bounds;
			bounds2.center += b;
			bounds.Encapsulate(bounds2);
			bounds.min -= Vector3.one * 0.5f;
			bounds.max += Vector3.one * 0.5f;
			Vector3 center = bounds.center;
			Vector3 extents = bounds.extents;
			float num = 1.4142135f * Mathf.Max(Mathf.Max(extents.x, extents.y), extents.z);
			float num2 = num * num;
			Vector3 vector = default(Vector3);
			this.nativeScene = scene.nativeScene;
			if (!this.nativeScene.valid)
			{
				return 0;
			}
			foreach (NativePortal nativePortal in this.nativeScene.portals)
			{
				if (nativePortal.travellerFlags.HasAllFlags(PortalTravellerFlags.Player))
				{
					PortalHandle handle = nativePortal.handle;
					float3 center2 = nativePortal.transform.center;
					float num3 = math.max(nativePortal.dimensions.x, nativePortal.dimensions.y);
					float num4 = num3 * num3;
					vector.x = center2.x - center.x;
					vector.y = center2.y - center.y;
					vector.z = center2.z - center.z;
					if (vector.sqrMagnitude - num2 <= num4)
					{
						PortalAwareRenderer.CacheBoundsVertices(ref center, ref extents);
						PortalAwareRenderer.CachePortalVertices(nativePortal);
						if (PortalAwareRenderer.IntersectCachedShapes())
						{
							handles.Add(handle);
							this.portalHashCodes.Add(handle.PackedKey);
						}
					}
				}
			}
			this.nativeScene = scene.nativeScene;
			PortalAwarePlayerCollider.portalSortCenter = this.targetCollider.bounds.center;
			handles.Sort(PortalAwarePlayerCollider.portalSortComparison);
			for (int i = handles.Count - 1; i >= 0; i--)
			{
				PortalHandle portalHandle = handles[i];
				if (this.portalHashCodes.Contains(portalHandle.Reverse().PackedKey))
				{
					handles.RemoveAt(i);
					this.portalHashCodes.Remove(portalHandle.PackedKey);
				}
			}
			return handles.Count;
		}

		// Token: 0x06002B87 RID: 11143 RVA: 0x00142810 File Offset: 0x00140A10
		private void DeactivateClones()
		{
			foreach (PortalAwarePlayerCollider.Clone clone in this.clones)
			{
				this.DeactivateClone(clone);
			}
		}

		// Token: 0x06002B88 RID: 11144 RVA: 0x00142864 File Offset: 0x00140A64
		private void ActivateClone(PortalAwarePlayerCollider.Clone clone)
		{
			if (clone == null || clone.GameObject == null)
			{
				return;
			}
			clone.GameObject.SetActive(true);
			clone.GroundCheck.ForceGroundCheck();
			clone.SlopeCheck.ForceGroundCheck();
			clone.WallCheck.UpdateOnWall();
		}

		// Token: 0x06002B89 RID: 11145 RVA: 0x001428B0 File Offset: 0x00140AB0
		private void DeactivateClone(PortalAwarePlayerCollider.Clone clone)
		{
			if (clone == null || clone.GameObject == null)
			{
				return;
			}
			clone.GameObject.SetActive(false);
		}

		// Token: 0x06002B8A RID: 11146 RVA: 0x001428D0 File Offset: 0x00140AD0
		private void CreateClone()
		{
			GameObject gameObject = new GameObject("Player Collider Clone")
			{
				layer = this.targetCollider.gameObject.layer
			};
			CapsuleCollider capsuleCollider = gameObject.AddComponent<CapsuleCollider>();
			capsuleCollider.hasModifiableContacts = true;
			capsuleCollider.sharedMaterial = this.targetCollider.sharedMaterial;
			this.ApplyCapsuleColliderProperties(capsuleCollider);
			Rigidbody rigidbody = gameObject.AddComponent<Rigidbody>();
			rigidbody.interpolation = RigidbodyInterpolation.None;
			rigidbody.collisionDetectionMode = this.rb.collisionDetectionMode;
			rigidbody.SetGravityMode(false);
			rigidbody.constraints = RigidbodyConstraints.FreezeRotation;
			rigidbody.mass = this.rb.mass;
			PortalAwarePlayerColliderClone portalAwarePlayerColliderClone = gameObject.AddComponent<PortalAwarePlayerColliderClone>();
			portalAwarePlayerColliderClone.TargetRigidbody = this.rb;
			WallCheck wallCheck = Object.Instantiate<WallCheck>(this.wcTemplate, gameObject.transform);
			Object.Destroy(wallCheck.GetComponent<AudioSource>());
			Vector3 localPosition;
			Quaternion localRotation;
			this.wcTemplate.transform.GetLocalPositionAndRotation(out localPosition, out localRotation);
			wallCheck.transform.SetLocalPositionAndRotation(localPosition, localRotation);
			this.wcGroup.AddInstance(wallCheck);
			GroundCheck groundCheck = Object.Instantiate<GroundCheck>(this.scTemplate, gameObject.transform);
			Object.Destroy(groundCheck.GetComponent<GroundCheckGroup>());
			Object.Destroy(groundCheck.GetComponent<AudioSource>());
			Vector3 localPosition2;
			Quaternion localRotation2;
			this.scTemplate.transform.GetLocalPositionAndRotation(out localPosition2, out localRotation2);
			groundCheck.transform.SetLocalPositionAndRotation(localPosition2, localRotation2);
			groundCheck.ForceGroundCheck();
			this.scGroup.AddInstance(groundCheck);
			GroundCheck groundCheck2 = Object.Instantiate<GroundCheck>(this.gcTemplate, gameObject.transform);
			Object.Destroy(groundCheck2.GetComponent<GroundCheckGroup>());
			Object.Destroy(groundCheck2.GetComponent<AudioSource>());
			foreach (object obj in groundCheck2.transform)
			{
				Object.Destroy(((Transform)obj).gameObject);
			}
			Vector3 localPosition3;
			Quaternion localRotation3;
			this.gcTemplate.transform.GetLocalPositionAndRotation(out localPosition3, out localRotation3);
			groundCheck2.transform.SetLocalPositionAndRotation(localPosition3, localRotation3);
			groundCheck2.ForceGroundCheck();
			this.gcGroup.AddInstance(groundCheck2);
			ClimbStep climbStep = gameObject.AddComponent<ClimbStep>();
			climbStep.SetTarget(this.rb.transform, this.rb);
			PortalAwarePlayerCollider.Clone item = new PortalAwarePlayerCollider.Clone
			{
				GameObject = gameObject,
				Transform = gameObject.transform,
				Collider = capsuleCollider,
				Rigidbody = rigidbody,
				ColliderClone = portalAwarePlayerColliderClone,
				GroundCheck = groundCheck2,
				SlopeCheck = groundCheck,
				WallCheck = wallCheck,
				ClimbStep = climbStep
			};
			Physics.IgnoreCollision(capsuleCollider, this.targetCollider);
			for (int i = 0; i < this.clones.Count; i++)
			{
				Physics.IgnoreCollision(capsuleCollider, this.clones[i].Collider);
			}
			this.clones.Add(item);
			gameObject.SetActive(false);
		}

		// Token: 0x06002B8B RID: 11147 RVA: 0x00142BA4 File Offset: 0x00140DA4
		private void ApplyCapsuleColliderProperties(CapsuleCollider cc)
		{
			cc.height = this.targetCollider.height;
			cc.radius = this.targetCollider.radius;
			cc.center = this.targetCollider.center;
			cc.direction = this.targetCollider.direction;
		}

		// Token: 0x06002B8C RID: 11148 RVA: 0x00142BF8 File Offset: 0x00140DF8
		private unsafe void Awake()
		{
			this.rb = base.GetComponent<Rigidbody>();
			this.targetCollider.hasModifiableContacts = true;
			PortalManagerV2 portalManagerV;
			if (!MonoSingleton<PortalManagerV2>.TryGetInstance(out portalManagerV))
			{
				return;
			}
			PortalAwarePlayerCollider.portalSortComparison = delegate(PortalHandle a, PortalHandle b)
			{
				NativePortal nativePortal = *this.nativeScene.LookupPortal(a);
				NativePortal nativePortal2 = *this.nativeScene.LookupPortal(b);
				Vector3 centerManaged = nativePortal.transform.centerManaged;
				Vector3 centerManaged2 = nativePortal2.transform.centerManaged;
				float num = Vector3.SqrMagnitude(centerManaged - PortalAwarePlayerCollider.portalSortCenter);
				float value = Vector3.SqrMagnitude(centerManaged2 - PortalAwarePlayerCollider.portalSortCenter);
				return num.CompareTo(value);
			};
		}

		// Token: 0x06002B8D RID: 11149 RVA: 0x00142C38 File Offset: 0x00140E38
		private void OnEnable()
		{
			Physics.ContactModifyEvent += this.ModifyEvent;
			Physics.ContactModifyEventCCD += this.ModifyEvent;
		}

		// Token: 0x06002B8E RID: 11150 RVA: 0x00142C5C File Offset: 0x00140E5C
		private void OnDisable()
		{
			Physics.ContactModifyEvent -= this.ModifyEvent;
			Physics.ContactModifyEventCCD -= this.ModifyEvent;
		}

		// Token: 0x06002B8F RID: 11151 RVA: 0x00142C80 File Offset: 0x00140E80
		private void OnDestroy()
		{
			if (this.wcGroup != null)
			{
				foreach (PortalAwarePlayerCollider.Clone clone in this.clones)
				{
					this.wcGroup.RemoveInstance(clone.WallCheck);
				}
			}
			foreach (PortalAwarePlayerCollider.Clone clone2 in this.clones)
			{
				if (clone2 != null && !(clone2.GameObject == null))
				{
					Object.Destroy(clone2.GameObject);
				}
			}
		}

		// Token: 0x06002B90 RID: 11152 RVA: 0x00142D44 File Offset: 0x00140F44
		private void ModifyEvent(PhysicsScene scene, NativeArray<ModifiableContactPair> pairs)
		{
			foreach (ModifiableContactPair modifiableContactPair in pairs)
			{
				int i = 0;
				while (i < modifiableContactPair.contactCount)
				{
					UnityEngine.Plane plane;
					if (!this.colliderPortalPlanes.TryGetValue(modifiableContactPair.colliderInstanceID, out plane))
					{
						goto IL_51;
					}
					Vector3 point = modifiableContactPair.GetPoint(i);
					if (!plane.GetSide(point))
					{
						goto IL_51;
					}
					modifiableContactPair.IgnoreContact(i);
					IL_C0:
					i++;
					continue;
					IL_51:
					Matrix4x4 matrix4x;
					if (this.colliderTravelMatrices.TryGetValue(modifiableContactPair.colliderInstanceID, out matrix4x))
					{
						modifiableContactPair.IgnoreContact(i);
						float num = modifiableContactPair.GetMaxImpulse(i);
						num = Mathf.Max(num, modifiableContactPair.bodyVelocity.magnitude);
						modifiableContactPair.SetMaxImpulse(i, num);
						Vector3 normal = modifiableContactPair.GetNormal(i);
						modifiableContactPair.SetNormal(i, matrix4x.MultiplyVector(normal).normalized);
						goto IL_C0;
					}
					goto IL_C0;
				}
			}
		}

		// Token: 0x04003565 RID: 13669
		private static readonly List<PortalHandle> reusablePortalHandles = new List<PortalHandle>();

		// Token: 0x04003566 RID: 13670
		private readonly ConcurrentDictionary<int, Matrix4x4> colliderTravelMatrices = new ConcurrentDictionary<int, Matrix4x4>();

		// Token: 0x04003567 RID: 13671
		private readonly ConcurrentDictionary<int, UnityEngine.Plane> colliderPortalPlanes = new ConcurrentDictionary<int, UnityEngine.Plane>();

		// Token: 0x04003568 RID: 13672
		private readonly List<PortalAwarePlayerCollider.Clone> clones = new List<PortalAwarePlayerCollider.Clone>();

		// Token: 0x04003569 RID: 13673
		private readonly RaycastHit[] reusableHits = new RaycastHit[32];

		// Token: 0x0400356A RID: 13674
		private readonly HashSet<PortalHandle> portalsToIgnore = new HashSet<PortalHandle>();

		// Token: 0x0400356B RID: 13675
		private readonly HashSet<long> portalHashCodes = new HashSet<long>();

		// Token: 0x0400356C RID: 13676
		[TupleElementNames(new string[]
		{
			"handle",
			"plane"
		})]
		private readonly List<ValueTuple<PortalHandle, UnityEngine.Plane>> activePortals = new List<ValueTuple<PortalHandle, UnityEngine.Plane>>();

		// Token: 0x0400356D RID: 13677
		private static Comparison<PortalHandle> portalSortComparison;

		// Token: 0x0400356E RID: 13678
		private static Vector3 portalSortCenter;

		// Token: 0x0400356F RID: 13679
		[SerializeField]
		private CapsuleCollider targetCollider;

		// Token: 0x04003570 RID: 13680
		[SerializeField]
		private ClimbStep climbStep;

		// Token: 0x04003571 RID: 13681
		[SerializeField]
		private GroundCheckGroup scGroup;

		// Token: 0x04003572 RID: 13682
		[SerializeField]
		private GroundCheckGroup gcGroup;

		// Token: 0x04003573 RID: 13683
		[SerializeField]
		private WallCheckGroup wcGroup;

		// Token: 0x04003574 RID: 13684
		[SerializeField]
		private WallCheck wcTemplate;

		// Token: 0x04003575 RID: 13685
		[SerializeField]
		private GroundCheck gcTemplate;

		// Token: 0x04003576 RID: 13686
		[SerializeField]
		private GroundCheck scTemplate;

		// Token: 0x04003577 RID: 13687
		[SerializeField]
		private LayerMask blockerLayerMask;

		// Token: 0x04003578 RID: 13688
		private Rigidbody rb;

		// Token: 0x04003579 RID: 13689
		private NativePortalScene nativeScene;

		// Token: 0x02000717 RID: 1815
		private class Clone
		{
			// Token: 0x0400357A RID: 13690
			public GameObject GameObject;

			// Token: 0x0400357B RID: 13691
			public Transform Transform;

			// Token: 0x0400357C RID: 13692
			public CapsuleCollider Collider;

			// Token: 0x0400357D RID: 13693
			public Rigidbody Rigidbody;

			// Token: 0x0400357E RID: 13694
			public PortalAwarePlayerColliderClone ColliderClone;

			// Token: 0x0400357F RID: 13695
			public GroundCheck GroundCheck;

			// Token: 0x04003580 RID: 13696
			public GroundCheck SlopeCheck;

			// Token: 0x04003581 RID: 13697
			public WallCheck WallCheck;

			// Token: 0x04003582 RID: 13698
			public ClimbStep ClimbStep;

			// Token: 0x04003583 RID: 13699
			public bool WasActive;
		}
	}
}
