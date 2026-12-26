using System;
using System.Runtime.CompilerServices;

namespace ULTRAKILL.Portal
{
	// Token: 0x020006C4 RID: 1732
	public static class PortalSideExtensions
	{
		// Token: 0x060029DA RID: 10714 RVA: 0x00137E9C File Offset: 0x0013609C
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static PortalSide Reverse(this PortalSide side)
		{
			return side ^ (PortalSide)3;
		}

		// Token: 0x060029DB RID: 10715 RVA: 0x00137EA2 File Offset: 0x001360A2
		public static PortalDirection GetDirection(this PortalSide side)
		{
			if (side != PortalSide.Enter)
			{
				return PortalDirection.ExitToEnter;
			}
			return PortalDirection.EnterToExit;
		}

		// Token: 0x060029DC RID: 10716 RVA: 0x00137EAC File Offset: 0x001360AC
		public static PortalSideFlags ToFlags(this PortalSide side)
		{
			PortalSideFlags result;
			if (side != PortalSide.Enter)
			{
				if (side != PortalSide.Exit)
				{
					result = PortalSideFlags.None;
				}
				else
				{
					result = PortalSideFlags.Exit;
				}
			}
			else
			{
				result = PortalSideFlags.Enter;
			}
			return result;
		}
	}
}
