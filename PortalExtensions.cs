using System;
using ULTRAKILL.Portal.Geometry;
using ULTRAKILL.Portal.Native;
using UnityEngine;

namespace ULTRAKILL.Portal
{
	// Token: 0x020006D0 RID: 1744
	public static class PortalExtensions
	{
		// Token: 0x06002A05 RID: 10757 RVA: 0x00138C49 File Offset: 0x00136E49
		public static bool IsFacingDown(this Portal portal, PortalSide side)
		{
			return portal.GetTransform(side).IsFacingDown();
		}

		// Token: 0x06002A06 RID: 10758 RVA: 0x00138C57 File Offset: 0x00136E57
		public static bool IsAnyTransformTilted(this Portal portal)
		{
			return portal.entryTransform.IsTilted() || portal.exitTransform.IsTilted();
		}

		// Token: 0x06002A07 RID: 10759 RVA: 0x00138C73 File Offset: 0x00136E73
		public static bool IsAnyTransformRotated(this Portal portal)
		{
			return portal.entryTransform.IsRotated() || portal.exitTransform.IsRotated();
		}

		// Token: 0x06002A08 RID: 10760 RVA: 0x00138C90 File Offset: 0x00136E90
		public static Vector3 AdjustIntercept(this Portal portal, PortalSide side, Vector3 worldIntersect, float padding)
		{
			NativePortalTransform transform = portal.GetTransform(side);
			Vector3 vector = transform.toLocalManaged.MultiplyPoint3x4(worldIntersect);
			float x = vector.x;
			float y = vector.y;
			PlaneShape shape = portal.GetShape();
			float num = shape.width / 2f - padding;
			if (num < 0f)
			{
				num = 0f;
			}
			float num2 = shape.height / 2f - padding;
			if (num2 < 0f)
			{
				num2 = 0f;
			}
			if ((double)x > 0.0 && x > num)
			{
				vector.x = num;
			}
			if ((double)x < 0.0 && x < -num)
			{
				vector.x = -num;
			}
			if ((double)y > 0.0 && y > num2)
			{
				vector.y = num2;
			}
			if ((double)y < 0.0 && y < -num2)
			{
				vector.y = -num2;
			}
			return transform.toWorldManaged.MultiplyPoint3x4(vector);
		}
	}
}
