using System;

namespace ULTRAKILL.Portal
{
	// Token: 0x020006C9 RID: 1737
	[Flags]
	public enum PortalTravellerFlags
	{
		// Token: 0x040033E2 RID: 13282
		None = 0,
		// Token: 0x040033E3 RID: 13283
		Player = 2,
		// Token: 0x040033E4 RID: 13284
		PlayerProjectile = 4,
		// Token: 0x040033E5 RID: 13285
		Enemy = 8,
		// Token: 0x040033E6 RID: 13286
		EnemyProjectile = 16,
		// Token: 0x040033E7 RID: 13287
		Other = 32
	}
}
