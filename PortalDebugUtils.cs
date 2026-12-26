using System;
using UnityEngine;

namespace ULTRAKILL.Portal
{
	// Token: 0x02000712 RID: 1810
	public static class PortalDebugUtils
	{
		// Token: 0x06002B73 RID: 11123 RVA: 0x00141AF8 File Offset: 0x0013FCF8
		public static void DrawRaycast(Vector3 start, Vector3 end, PortalTraversalV2[] traversals, Color color, float duration)
		{
			foreach (PortalTraversalV2 portalTraversalV in traversals)
			{
			}
		}

		// Token: 0x06002B74 RID: 11124 RVA: 0x00141B20 File Offset: 0x0013FD20
		public static void DrawPortalSequence(Vector3 start, PortalHandleSequence portalSeq, Color color, float duration)
		{
			foreach (PortalHandle handle in portalSeq)
			{
				PortalUtils.GetTransform(handle, false).center;
				PortalUtils.GetTransform(handle, true).center;
			}
		}
	}
}
