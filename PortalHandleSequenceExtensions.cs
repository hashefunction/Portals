using System;
using System.Collections.Generic;

namespace ULTRAKILL.Portal
{
	// Token: 0x020006D3 RID: 1747
	public static class PortalHandleSequenceExtensions
	{
		// Token: 0x06002A2D RID: 10797 RVA: 0x001394C9 File Offset: 0x001376C9
		public static PortalHandleSequence Then(this PortalHandleSequence seq, PortalHandle thenHandle)
		{
			return seq.Then(MonoSingleton<PortalManagerV2>.Instance.Scene, thenHandle);
		}

		// Token: 0x06002A2E RID: 10798 RVA: 0x001394DD File Offset: 0x001376DD
		public static PortalHandleSequence StartFrom(this PortalHandleSequence seq, PortalHandle fromHandle)
		{
			return seq.StartFrom(MonoSingleton<PortalManagerV2>.Instance.Scene, fromHandle);
		}

		// Token: 0x06002A2F RID: 10799 RVA: 0x001394F4 File Offset: 0x001376F4
		public static PortalHandleSequence ToPortalHandleSequence(this IEnumerable<PortalHandle> handles)
		{
			if (handles == null)
			{
				return PortalHandleSequence.Empty;
			}
			List<PortalHandle> list = new List<PortalHandle>();
			foreach (PortalHandle item in handles)
			{
				list.Add(item);
			}
			return new PortalHandleSequence(list.ToArray());
		}

		// Token: 0x06002A30 RID: 10800 RVA: 0x00139558 File Offset: 0x00137758
		public static bool AllHasFlag(this PortalHandleSequence seq, PortalTravellerFlags flag)
		{
			for (int i = 0; i < seq.Count; i++)
			{
				PortalHandle portalHandle = seq[i];
				if (!PortalUtils.GetPortalObject(portalHandle).GetTravelFlags(portalHandle.side).HasFlag(flag))
				{
					return false;
				}
			}
			return true;
		}
	}
}
