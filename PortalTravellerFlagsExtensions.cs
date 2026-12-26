using System;

namespace ULTRAKILL.Portal
{
	// Token: 0x020006CB RID: 1739
	public static class PortalTravellerFlagsExtensions
	{
		// Token: 0x060029E2 RID: 10722 RVA: 0x00137F40 File Offset: 0x00136140
		public static bool HasFlags(this PortalTravellerFlags flags, PortalTravellerFlags otherFlags)
		{
			return flags.HasAllFlags(otherFlags);
		}

		// Token: 0x060029E3 RID: 10723 RVA: 0x00137F49 File Offset: 0x00136149
		public static bool HasType(this PortalTravellerFlags flags, PortalTravellerType type)
		{
			return flags.HasFlags(type.ToFlags());
		}
	}
}
