using System;
using ULTRAKILL.Portal.Native;
using UnityEngine;

namespace ULTRAKILL.Portal
{
	// Token: 0x020006E0 RID: 1760
	public struct ParticleHit
	{
		// Token: 0x04003478 RID: 13432
		public bool raycast;

		// Token: 0x04003479 RID: 13433
		public int index;

		// Token: 0x0400347A RID: 13434
		public NativePortalIntersection intersection;

		// Token: 0x0400347B RID: 13435
		public RaycastHit hit;
	}
}
