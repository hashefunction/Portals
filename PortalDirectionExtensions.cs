using System;

namespace ULTRAKILL.Portal
{
	// Token: 0x020006C7 RID: 1735
	public static class PortalDirectionExtensions
	{
		// Token: 0x060029DE RID: 10718 RVA: 0x00137EE3 File Offset: 0x001360E3
		public static PortalSide GetEntrySide(this PortalDirection direction)
		{
			if (direction != PortalDirection.EnterToExit)
			{
				return PortalSide.Exit;
			}
			return PortalSide.Enter;
		}

		// Token: 0x060029DF RID: 10719 RVA: 0x00137EEB File Offset: 0x001360EB
		public static PortalSide GetExitSide(this PortalDirection direction)
		{
			if (direction != PortalDirection.EnterToExit)
			{
				return PortalSide.Enter;
			}
			return PortalSide.Exit;
		}

		// Token: 0x060029E0 RID: 10720 RVA: 0x00137EF3 File Offset: 0x001360F3
		public static PortalDirection Reverse(this PortalDirection direction)
		{
			if (direction != PortalDirection.EnterToExit)
			{
				return PortalDirection.EnterToExit;
			}
			return PortalDirection.ExitToEnter;
		}
	}
}
