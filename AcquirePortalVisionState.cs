using System;
using ULTRAKILL.Enemy;

namespace ULTRAKILL.Portal
{
	// Token: 0x02000710 RID: 1808
	public class AcquirePortalVisionState
	{
		// Token: 0x170003E0 RID: 992
		// (get) Token: 0x06002B66 RID: 11110 RVA: 0x00141A56 File Offset: 0x0013FC56
		// (set) Token: 0x06002B67 RID: 11111 RVA: 0x00141A5E File Offset: 0x0013FC5E
		public TargetData target { get; private set; }

		// Token: 0x170003E1 RID: 993
		// (get) Token: 0x06002B68 RID: 11112 RVA: 0x00141A67 File Offset: 0x0013FC67
		// (set) Token: 0x06002B69 RID: 11113 RVA: 0x00141A6F File Offset: 0x0013FC6F
		public AcquirePortalVisionType type { get; private set; }

		// Token: 0x170003E2 RID: 994
		// (get) Token: 0x06002B6A RID: 11114 RVA: 0x00141A78 File Offset: 0x0013FC78
		// (set) Token: 0x06002B6B RID: 11115 RVA: 0x00141A80 File Offset: 0x0013FC80
		public bool started { get; private set; }

		// Token: 0x170003E3 RID: 995
		// (get) Token: 0x06002B6C RID: 11116 RVA: 0x00141A89 File Offset: 0x0013FC89
		// (set) Token: 0x06002B6D RID: 11117 RVA: 0x00141A91 File Offset: 0x0013FC91
		public bool completed { get; private set; }

		// Token: 0x06002B6E RID: 11118 RVA: 0x00141A9C File Offset: 0x0013FC9C
		public AcquirePortalVisionState()
		{
			this.Reset(AcquirePortalVisionType.NONE, default(TargetData));
		}

		// Token: 0x06002B6F RID: 11119 RVA: 0x00141ABF File Offset: 0x0013FCBF
		public void SetType(AcquirePortalVisionType type)
		{
			this.type = type;
		}

		// Token: 0x06002B70 RID: 11120 RVA: 0x00141AC8 File Offset: 0x0013FCC8
		public void Start()
		{
			this.started = true;
		}

		// Token: 0x06002B71 RID: 11121 RVA: 0x00141AD1 File Offset: 0x0013FCD1
		public void Complete()
		{
			this.completed = true;
		}

		// Token: 0x06002B72 RID: 11122 RVA: 0x00141ADA File Offset: 0x0013FCDA
		public void Reset(AcquirePortalVisionType type = AcquirePortalVisionType.NONE, TargetData target = default(TargetData))
		{
			this.type = type;
			this.target = target;
			this.started = false;
			this.completed = false;
		}
	}
}
