using System;
using System.Runtime.CompilerServices;

namespace ULTRAKILL.Portal
{
	// Token: 0x020006FE RID: 1790
	public struct PortalHandle : IEquatable<PortalHandle>
	{
		// Token: 0x06002AEB RID: 10987 RVA: 0x0013FC0A File Offset: 0x0013DE0A
		public PortalHandle(int instanceId, PortalSide side)
		{
			this.side = side;
			this.instanceId = instanceId;
		}

		// Token: 0x06002AEC RID: 10988 RVA: 0x0013FC1A File Offset: 0x0013DE1A
		public readonly PortalHandle Reverse()
		{
			return new PortalHandle(this.instanceId, this.side.Reverse());
		}

		// Token: 0x06002AED RID: 10989 RVA: 0x0013FC32 File Offset: 0x0013DE32
		public override readonly string ToString()
		{
			return string.Format("PortalHandle(id: {0}, side: {1})", this.instanceId, this.side);
		}

		// Token: 0x06002AEE RID: 10990 RVA: 0x0013FC54 File Offset: 0x0013DE54
		public override readonly int GetHashCode()
		{
			return this.instanceId ^ (int)this.side;
		}

		// Token: 0x06002AEF RID: 10991 RVA: 0x0013FC64 File Offset: 0x0013DE64
		[NullableContext(2)]
		public override readonly bool Equals(object obj)
		{
			if (obj is PortalHandle)
			{
				PortalHandle other = (PortalHandle)obj;
				return this.Equals(other);
			}
			return false;
		}

		// Token: 0x06002AF0 RID: 10992 RVA: 0x0013FC89 File Offset: 0x0013DE89
		public readonly bool Equals(PortalHandle other)
		{
			return this.instanceId == other.instanceId && this.side == other.side;
		}

		// Token: 0x06002AF1 RID: 10993 RVA: 0x0013FCA9 File Offset: 0x0013DEA9
		public readonly bool IsValid()
		{
			return this.instanceId != 0;
		}

		// Token: 0x06002AF2 RID: 10994 RVA: 0x0013FCB4 File Offset: 0x0013DEB4
		public static bool operator ==(PortalHandle left, PortalHandle right)
		{
			return left.Equals(right);
		}

		// Token: 0x06002AF3 RID: 10995 RVA: 0x0013FCBE File Offset: 0x0013DEBE
		public static bool operator !=(PortalHandle left, PortalHandle right)
		{
			return !left.Equals(right);
		}

		// Token: 0x06002AF4 RID: 10996 RVA: 0x0013FCCC File Offset: 0x0013DECC
		public readonly int CompareTo(PortalHandle other)
		{
			int num = this.instanceId.CompareTo(other.instanceId);
			if (num == 0)
			{
				num = this.side.CompareTo(other.side);
			}
			return num;
		}

		// Token: 0x170003DF RID: 991
		// (get) Token: 0x06002AF5 RID: 10997 RVA: 0x0013FD0C File Offset: 0x0013DF0C
		public readonly long PackedKey
		{
			get
			{
				return (long)((ulong)this.side << 32 | (ulong)this.instanceId);
			}
		}

		// Token: 0x04003529 RID: 13609
		public int instanceId;

		// Token: 0x0400352A RID: 13610
		public PortalSide side;

		// Token: 0x0400352B RID: 13611
		public static readonly PortalHandle None = new PortalHandle(0, PortalSide.Enter);
	}
}
