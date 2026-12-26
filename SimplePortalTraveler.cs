using System;
using ULTRAKILL.Portal.Native;
using UnityEngine;

namespace ULTRAKILL.Portal
{
	// Token: 0x02000721 RID: 1825
	public class SimplePortalTraveler : MonoBehaviour, IPortalTraveller
	{
		// Token: 0x170003E6 RID: 998
		// (get) Token: 0x06002BDB RID: 11227 RVA: 0x001459BD File Offset: 0x00143BBD
		// (set) Token: 0x06002BDC RID: 11228 RVA: 0x001459C5 File Offset: 0x00143BC5
		public PortalTravellerType travellerType { get; private set; }

		// Token: 0x06002BDD RID: 11229 RVA: 0x001459CE File Offset: 0x00143BCE
		public void SetType(PortalTravellerType type)
		{
			this.travellerType = type;
		}

		// Token: 0x06002BDE RID: 11230 RVA: 0x001459D8 File Offset: 0x00143BD8
		private void OnEnable()
		{
			this.CacheTravelerValues();
			PortalManagerV2 portalManagerV;
			if (MonoSingleton<PortalManagerV2>.TryGetInstance(out portalManagerV))
			{
				portalManagerV.UpdateTraveller(this);
			}
		}

		// Token: 0x06002BDF RID: 11231 RVA: 0x001459FB File Offset: 0x00143BFB
		private void Awake()
		{
			this.rb = base.GetComponent<Rigidbody>();
			this.trail = base.GetComponent<TrailRenderer>();
			if (this.clearTrail && !this.trail)
			{
				this.trail = base.GetComponentInChildren<TrailRenderer>(true);
			}
		}

		// Token: 0x06002BE0 RID: 11232 RVA: 0x00145A37 File Offset: 0x00143C37
		private void Start()
		{
			this.pm = MonoSingleton<PortalManagerV2>.Instance;
			this.pm.AddTraveller(this, base.destroyCancellationToken);
		}

		// Token: 0x06002BE1 RID: 11233 RVA: 0x00145A58 File Offset: 0x00143C58
		private void OnDestroy()
		{
			bool isLoaded = base.gameObject.scene.isLoaded;
		}

		// Token: 0x06002BE2 RID: 11234 RVA: 0x00145A79 File Offset: 0x00143C79
		private void FixedUpdate()
		{
			this.CacheTravelerValues();
		}

		// Token: 0x06002BE3 RID: 11235 RVA: 0x00145A81 File Offset: 0x00143C81
		private void CacheTravelerValues()
		{
			if (this.rb)
			{
				this.cachedRbPos = this.rb.position;
				this.cachedRbVel = this.rb.velocity;
			}
		}

		// Token: 0x06002BE4 RID: 11236 RVA: 0x00145AB4 File Offset: 0x00143CB4
		public bool? OnTravel(PortalTravelDetails details)
		{
			if (this.onTravelOverride != null)
			{
				this.onTravelOverride(details);
				return null;
			}
			this.Travel(details);
			PortalManagerV2.TravelCallback travelCallback = this.onTravel;
			if (travelCallback != null)
			{
				travelCallback(details);
			}
			return new bool?(true);
		}

		// Token: 0x06002BE5 RID: 11237 RVA: 0x00145B00 File Offset: 0x00143D00
		public void Travel(PortalTravelDetails details)
		{
			Matrix4x4 enterToExit = details.enterToExit;
			if (this.transformPosition)
			{
				Vector3 vector = base.transform.position;
				vector = enterToExit.MultiplyPoint3x4(vector);
				this.rb.position = vector;
				base.transform.position = vector;
				this.cachedRbPos = vector;
			}
			if (this.transformRotation)
			{
				Quaternion quaternion = base.transform.rotation;
				quaternion = enterToExit.rotation * quaternion;
				this.rb.rotation = quaternion;
				base.transform.rotation = quaternion;
			}
			if (this.transformVelocity && this.rb)
			{
				Vector3 vector2 = this.rb.velocity;
				vector2 = enterToExit.MultiplyVector(vector2);
				this.rb.velocity = vector2;
				this.cachedRbVel = vector2;
			}
			if (this.clearTrail && this.trail)
			{
				this.trail.Clear();
			}
		}

		// Token: 0x06002BE6 RID: 11238 RVA: 0x00145BE8 File Offset: 0x00143DE8
		public void OnTeleportBlocked(PortalTravelDetails details)
		{
			if (this.onTravelBlocked != null)
			{
				this.onTravelBlocked(details);
				return;
			}
			PortalHandle enterHandle = details.enterHandle;
			NativePortalTransform transform = PortalUtils.GetPortalObject(enterHandle).GetTransform(enterHandle.side);
			Vector3 vector = details.intersection + transform.backManaged * 0.01f;
			Vector3 normalized = Vector3.Reflect(this.rb.velocity, transform.back).normalized;
			base.transform.position = vector;
			base.transform.LookAt(vector + normalized);
			this.rb.velocity = normalized * this.rb.velocity.magnitude;
		}

		// Token: 0x170003E7 RID: 999
		// (get) Token: 0x06002BE7 RID: 11239 RVA: 0x0001684A File Offset: 0x00014A4A
		public int id
		{
			get
			{
				return base.GetInstanceID();
			}
		}

		// Token: 0x170003E8 RID: 1000
		// (get) Token: 0x06002BE8 RID: 11240 RVA: 0x00145CAA File Offset: 0x00143EAA
		// (set) Token: 0x06002BE9 RID: 11241 RVA: 0x00145CB2 File Offset: 0x00143EB2
		public int? targetId { get; set; }

		// Token: 0x170003E9 RID: 1001
		// (get) Token: 0x06002BEA RID: 11242 RVA: 0x00145CBB File Offset: 0x00143EBB
		public Vector3 travellerPosition
		{
			get
			{
				return this.cachedRbPos;
			}
		}

		// Token: 0x170003EA RID: 1002
		// (get) Token: 0x06002BEB RID: 11243 RVA: 0x00145CC3 File Offset: 0x00143EC3
		public Vector3 travellerVelocity
		{
			get
			{
				return this.cachedRbVel;
			}
		}

		// Token: 0x040035D8 RID: 13784
		[Header("Transforms")]
		public bool transformPosition = true;

		// Token: 0x040035D9 RID: 13785
		public bool transformRotation = true;

		// Token: 0x040035DA RID: 13786
		public bool transformVelocity = true;

		// Token: 0x040035DB RID: 13787
		[Header("Extras")]
		public bool clearTrail = true;

		// Token: 0x040035DC RID: 13788
		[HideInInspector]
		public Rigidbody rb;

		// Token: 0x040035DD RID: 13789
		[HideInInspector]
		public TrailRenderer trail;

		// Token: 0x040035DE RID: 13790
		private PortalManagerV2 pm;

		// Token: 0x040035DF RID: 13791
		public PortalManagerV2.TravelCallback onTravel;

		// Token: 0x040035E0 RID: 13792
		public Func<PortalTravelDetails, bool?> onTravelOverride;

		// Token: 0x040035E1 RID: 13793
		public PortalManagerV2.TravelCallback onTravelBlocked;

		// Token: 0x040035E2 RID: 13794
		private Vector3 cachedRbPos;

		// Token: 0x040035E3 RID: 13795
		private Vector3 cachedRbVel;
	}
}
