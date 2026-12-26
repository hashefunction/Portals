using System;

namespace ULTRAKILL.Portal
{
	// Token: 0x020006C5 RID: 1733
	public static class PortalSideFlagsExtensions
	{
		// Token: 0x060029DD RID: 10717 RVA: 0x00137ECE File Offset: 0x001360CE
		public static bool HasSide(this PortalSideFlags flags, PortalSide side)
		{
			if (side != PortalSide.Enter)
			{
				return flags.HasAllFlags(PortalSideFlags.Exit);
			}
			return flags.HasAllFlags(PortalSideFlags.Enter);
		}
	}
}
