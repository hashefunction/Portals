using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace ULTRAKILL.Portal
{
	// Token: 0x02000720 RID: 1824
	public class PortalIdentifier : MonoBehaviour
	{
		// Token: 0x170003E4 RID: 996
		// (get) Token: 0x06002BC9 RID: 11209 RVA: 0x001454D1 File Offset: 0x001436D1
		public bool IsValidLinkExist
		{
			get
			{
				return this.validLinkIdx.Count > 0;
			}
		}

		// Token: 0x170003E5 RID: 997
		// (get) Token: 0x06002BCA RID: 11210 RVA: 0x001454E1 File Offset: 0x001436E1
		// (set) Token: 0x06002BCB RID: 11211 RVA: 0x001454E9 File Offset: 0x001436E9
		public PortalHandle Handle
		{
			get
			{
				return this.handle;
			}
			set
			{
				this.handle = value;
			}
		}

		// Token: 0x06002BCC RID: 11212 RVA: 0x001454F2 File Offset: 0x001436F2
		public IEnumerable<PortalNavMeshLink> GetValidLinks()
		{
			return from validIndex in this.validLinkIdx
			select new PortalNavMeshLink(ref this.instances[validIndex], ref this.datas[validIndex], ref this.positions[validIndex]);
		}

		// Token: 0x06002BCD RID: 11213 RVA: 0x0014550C File Offset: 0x0014370C
		public bool GetClosestLink(Vector3 startPos, out PortalNavMeshLink portalLink)
		{
			if (this.validLinkIdx.Count < 1)
			{
				portalLink = null;
				return false;
			}
			int num = this.validLinkIdx[0];
			float num2 = Vector3.Distance(startPos, this.datas[num].startPosition);
			for (int i = 1; i < this.validLinkIdx.Count; i++)
			{
				int num3 = this.validLinkIdx[i];
				NavMeshLinkData navMeshLinkData = this.datas[num3];
				float num4 = Vector3.Distance(startPos, navMeshLinkData.startPosition);
				if (num4 < num2)
				{
					num2 = num4;
					num = num3;
				}
			}
			portalLink = new PortalNavMeshLink(ref this.instances[num], ref this.datas[num], ref this.positions[num]);
			return true;
		}

		// Token: 0x06002BCE RID: 11214 RVA: 0x001455C8 File Offset: 0x001437C8
		public bool TryGetOther(out PortalIdentifier other)
		{
			other = null;
			PortalManagerV2 instance = MonoSingleton<PortalManagerV2>.Instance;
			if (instance == null || instance.Scene == null || !this.handle.IsValid())
			{
				return false;
			}
			PortalHandle key = this.handle.Reverse();
			return MonoSingleton<PortalManagerV2>.Instance.Scene.portalIdentifiersLookup.TryGetValue(key, out other);
		}

		// Token: 0x06002BCF RID: 11215 RVA: 0x00145620 File Offset: 0x00143820
		public void ResetDirtiness()
		{
			this.dirty = false;
		}

		// Token: 0x06002BD0 RID: 11216 RVA: 0x0014562C File Offset: 0x0014382C
		public void SetLinks(NavMeshLinkData[] datas, NavMeshLinkInstance[] instances, Vector3[] positions)
		{
			this.validLinkIdx.Clear();
			this.datas = datas;
			this.instances = instances;
			this.positions = positions;
			for (int i = 0; i < instances.Length; i++)
			{
				if (instances[i].valid)
				{
					this.validLinkIdx.Add(i);
				}
			}
		}

		// Token: 0x06002BD1 RID: 11217 RVA: 0x00145684 File Offset: 0x00143884
		public void RemoveQueuedLinks()
		{
			List<NavMeshLinkInstance> list = this.isRemoveLinkFromOther ? this.linksToRemove[1] : this.linksToRemove[0];
			for (int i = 0; i < list.Count; i++)
			{
				list[i].Remove();
			}
			list.Clear();
			this.isRemoveLinkFromOther = !this.isRemoveLinkFromOther;
		}

		// Token: 0x06002BD2 RID: 11218 RVA: 0x001456E4 File Offset: 0x001438E4
		public void QueueLinksForRemoval()
		{
			if (this.instances == null)
			{
				return;
			}
			(this.isRemoveLinkFromOther ? this.linksToRemove[0] : this.linksToRemove[1]).AddRange(this.instances);
			this.validLinkIdx.Clear();
			this.dirty = true;
		}

		// Token: 0x06002BD3 RID: 11219 RVA: 0x00145734 File Offset: 0x00143934
		public bool UpdateDirtiness()
		{
			Vector3 lhs;
			Quaternion lhs2;
			base.transform.GetPositionAndRotation(out lhs, out lhs2);
			if (base.transform.hasChanged || lhs != this.lastPos || lhs2 != this.lastRot || this.isTraversable != this.lastIsTraversable)
			{
				this.dirty = true;
				PortalIdentifier portalIdentifier;
				if (this.TryGetOther(out portalIdentifier))
				{
					portalIdentifier.dirty = true;
				}
				base.transform.hasChanged = false;
			}
			this.lastPos = lhs;
			this.lastRot = lhs2;
			this.lastIsTraversable = this.isTraversable;
			return this.dirty;
		}

		// Token: 0x06002BD4 RID: 11220 RVA: 0x001457CC File Offset: 0x001439CC
		public bool CheckUpdateDiff()
		{
			this.lastUpdateTimer += Time.deltaTime;
			if (this.lastUpdateTimer > 0.1f || Vector3.Distance(this.updatePos, base.transform.position) > 0.5f || Quaternion.Angle(this.updateRot, base.transform.rotation) > 0.5f)
			{
				this.lastUpdateTimer = 0f;
				this.updateRot = base.transform.rotation;
				this.updatePos = base.transform.position;
				return true;
			}
			return false;
		}

		// Token: 0x06002BD5 RID: 11221 RVA: 0x00145862 File Offset: 0x00143A62
		private void OnDisable()
		{
			this.RemoveLinks();
			this.RemoveCurrentLinks();
			this.dirty = true;
			this.ResetData();
		}

		// Token: 0x06002BD6 RID: 11222 RVA: 0x00145880 File Offset: 0x00143A80
		private void RemoveCurrentLinks()
		{
			for (int i = 0; i < this.instances.Length; i++)
			{
				this.instances[i].Remove();
			}
		}

		// Token: 0x06002BD7 RID: 11223 RVA: 0x001458B4 File Offset: 0x00143AB4
		public void RemoveLinks()
		{
			for (int i = 0; i < this.linksToRemove.Length; i++)
			{
				for (int j = 0; j < this.linksToRemove[i].Count; j++)
				{
					this.linksToRemove[i][j].Remove();
				}
			}
		}

		// Token: 0x06002BD8 RID: 11224 RVA: 0x00145902 File Offset: 0x00143B02
		private void ResetData()
		{
			this.datas = Array.Empty<NavMeshLinkData>();
			this.instances = Array.Empty<NavMeshLinkInstance>();
			this.positions = Array.Empty<Vector3>();
			this.validLinkIdx.Clear();
		}

		// Token: 0x040035C9 RID: 13769
		private NavMeshLinkData[] datas = Array.Empty<NavMeshLinkData>();

		// Token: 0x040035CA RID: 13770
		private NavMeshLinkInstance[] instances = Array.Empty<NavMeshLinkInstance>();

		// Token: 0x040035CB RID: 13771
		private Vector3[] positions = Array.Empty<Vector3>();

		// Token: 0x040035CC RID: 13772
		private readonly List<int> validLinkIdx = new List<int>();

		// Token: 0x040035CD RID: 13773
		[NonSerialized]
		public bool isTraversable;

		// Token: 0x040035CE RID: 13774
		[NonSerialized]
		public bool lastIsTraversable;

		// Token: 0x040035CF RID: 13775
		[NonSerialized]
		private PortalHandle handle;

		// Token: 0x040035D0 RID: 13776
		[NonSerialized]
		private Vector3 lastPos;

		// Token: 0x040035D1 RID: 13777
		[NonSerialized]
		private Quaternion lastRot;

		// Token: 0x040035D2 RID: 13778
		[NonSerialized]
		private bool dirty = true;

		// Token: 0x040035D3 RID: 13779
		private readonly List<NavMeshLinkInstance>[] linksToRemove = new List<NavMeshLinkInstance>[]
		{
			new List<NavMeshLinkInstance>(),
			new List<NavMeshLinkInstance>()
		};

		// Token: 0x040035D4 RID: 13780
		private bool isRemoveLinkFromOther;

		// Token: 0x040035D5 RID: 13781
		private Quaternion updateRot;

		// Token: 0x040035D6 RID: 13782
		private Vector3 updatePos;

		// Token: 0x040035D7 RID: 13783
		private float lastUpdateTimer;
	}
}
