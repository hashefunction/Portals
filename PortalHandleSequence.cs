using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace ULTRAKILL.Portal
{
	// Token: 0x020006D1 RID: 1745
	public readonly struct PortalHandleSequence : IEquatable<PortalHandleSequence>, IEquatable<PortalHandle>, IEnumerable<PortalHandle>, IEnumerable, IEquatable<PortalTraversalV2[]>
	{
		// Token: 0x170003D1 RID: 977
		// (get) Token: 0x06002A09 RID: 10761 RVA: 0x00138D8B File Offset: 0x00136F8B
		public int Count
		{
			get
			{
				return (int)this.count;
			}
		}

		// Token: 0x170003D2 RID: 978
		// (get) Token: 0x06002A0A RID: 10762 RVA: 0x00138D93 File Offset: 0x00136F93
		public bool IsEmpty
		{
			get
			{
				return this.count <= 0;
			}
		}

		// Token: 0x06002A0B RID: 10763 RVA: 0x00138DA1 File Offset: 0x00136FA1
		public static PortalHandleSequence OfDepth(int depth)
		{
			return new PortalHandleSequence(new PortalHandle[depth]);
		}

		// Token: 0x06002A0C RID: 10764 RVA: 0x00138DB0 File Offset: 0x00136FB0
		public PortalHandleSequence Then(PortalScene scene, PortalHandle handle)
		{
			if (this.handles == null || this.handles.Length == 0)
			{
				return new PortalHandleSequence(new PortalHandle[]
				{
					handle
				});
			}
			if (!this.IsEmpty)
			{
				PortalHandleSequence portalHandleSequence = this;
				if (portalHandleSequence[portalHandleSequence.Count - 1] == handle)
				{
					return this;
				}
				portalHandleSequence = this;
				if (portalHandleSequence[portalHandleSequence.Count - 1].Reverse() == handle)
				{
					if (this.Count != 1)
					{
						return new PortalHandleSequence(this.Take(this.Count - 1).ToArray<PortalHandle>());
					}
					return PortalHandleSequence.Empty;
				}
			}
			return new PortalHandleSequence(this.handles.Append(handle).ToArray<PortalHandle>());
		}

		// Token: 0x06002A0D RID: 10765 RVA: 0x00138E7D File Offset: 0x0013707D
		public Span<PortalHandle> AsSpan()
		{
			return this.handles.AsSpan<PortalHandle>();
		}

		// Token: 0x06002A0E RID: 10766 RVA: 0x00138E8C File Offset: 0x0013708C
		public PortalHandleSequence Append(PortalHandle handle)
		{
			if (this.handles == null || this.handles.Length == 0)
			{
				return new PortalHandleSequence(new PortalHandle[]
				{
					handle
				});
			}
			PortalHandle[] array = new PortalHandle[(int)(this.count + 1)];
			this.handles.AsSpan<PortalHandle>().CopyTo(array);
			PortalHandle[] array2 = array;
			array2[array2.Length - 1] = handle;
			return new PortalHandleSequence(array);
		}

		// Token: 0x06002A0F RID: 10767 RVA: 0x00138EF8 File Offset: 0x001370F8
		public PortalHandleSequence StartFrom(PortalScene scene, PortalHandle handle)
		{
			if (this.handles == null || this.handles.Length == 0)
			{
				return new PortalHandleSequence(new PortalHandle[]
				{
					handle
				});
			}
			if (!this.IsEmpty)
			{
				if (this[0] == handle)
				{
					return this;
				}
				if (this[0].Reverse() == handle)
				{
					if (this.Count != 1)
					{
						return new PortalHandleSequence(this.Skip(1).ToArray<PortalHandle>());
					}
					return PortalHandleSequence.Empty;
				}
			}
			return new PortalHandleSequence(this.handles.Prepend(handle).ToArray<PortalHandle>());
		}

		// Token: 0x06002A10 RID: 10768 RVA: 0x00138FA0 File Offset: 0x001371A0
		public PortalHandleSequence Prepend(PortalHandle handle)
		{
			if (this.handles == null || this.handles.Length == 0)
			{
				return new PortalHandleSequence(new PortalHandle[]
				{
					handle
				});
			}
			return new PortalHandleSequence(this.handles.Prepend(handle).ToArray<PortalHandle>());
		}

		// Token: 0x06002A11 RID: 10769 RVA: 0x00138FE0 File Offset: 0x001371E0
		public PortalHandleSequence RemoveLast()
		{
			if (this.Count == 0)
			{
				return this;
			}
			if (this.Count == 1)
			{
				return PortalHandleSequence.Empty;
			}
			PortalHandle[] array = this.handles;
			Array.Resize<PortalHandle>(ref array, this.Count - 1);
			return new PortalHandleSequence(array);
		}

		// Token: 0x06002A12 RID: 10770 RVA: 0x00139028 File Offset: 0x00137228
		public PortalHandleSequence(params PortalTraversalV2[] traversals)
		{
			if (traversals == null || traversals.Length == 0)
			{
				this.handles = Array.Empty<PortalHandle>();
				this.count = 0;
				return;
			}
			this.handles = new PortalHandle[traversals.Length];
			this.count = (byte)traversals.Length;
			for (int i = 0; i < traversals.Length; i++)
			{
				this.handles[i] = traversals[i].portalHandle;
			}
		}

		// Token: 0x06002A13 RID: 10771 RVA: 0x0013908D File Offset: 0x0013728D
		public PortalHandleSequence(params PortalHandle[] handles)
		{
			if (handles == null || handles.Length == 0)
			{
				this.handles = Array.Empty<PortalHandle>();
				this.count = 0;
				return;
			}
			this.handles = handles;
			this.count = (byte)this.handles.Length;
		}

		// Token: 0x06002A14 RID: 10772 RVA: 0x001390C0 File Offset: 0x001372C0
		public static PortalHandleSequence Prepend(PortalHandle handle, params PortalTraversalV2[] traversals)
		{
			PortalHandle[] array = new PortalHandle[traversals.Length + 1];
			array[0] = handle;
			for (int i = 0; i < traversals.Length; i++)
			{
				array[i + 1] = traversals[i].portalHandle;
			}
			return new PortalHandleSequence(array);
		}

		// Token: 0x06002A15 RID: 10773 RVA: 0x0013910C File Offset: 0x0013730C
		public bool MatchesTraversals(in PortalTraversalV2[] traversals)
		{
			if (traversals.Length != this.Count)
			{
				return false;
			}
			for (int i = 0; i < traversals.Length; i++)
			{
				PortalHandle portalHandle = traversals[i].portalHandle;
				PortalHandle portalHandle2 = this.handles[i];
				if (portalHandle.instanceId != portalHandle2.instanceId)
				{
					return false;
				}
				if (portalHandle.side == portalHandle2.side)
				{
					return false;
				}
			}
			return true;
		}

		// Token: 0x06002A16 RID: 10774 RVA: 0x00139174 File Offset: 0x00137374
		public PortalHandleSequence Reversed()
		{
			if (this.handles == null || this.handles.Length == 0)
			{
				return this;
			}
			PortalHandle[] array = new PortalHandle[this.handles.Length];
			Span<PortalHandle> span = MemoryMarshal.CreateSpan<PortalHandle>(ref array[0], array.Length);
			Span<PortalHandle> span2 = MemoryMarshal.CreateSpan<PortalHandle>(ref this.handles[0], array.Length);
			for (int i = 0; i < span2.Length; i++)
			{
				int num = i + 1;
				ref PortalHandle ptr = ref span2[span2.Length - num];
				ref PortalHandle ptr2 = ref span[i];
				ptr2.instanceId = ptr.instanceId;
				ptr2.side = ((ptr.side == PortalSide.Enter) ? PortalSide.Exit : PortalSide.Enter);
			}
			return new PortalHandleSequence(array);
		}

		// Token: 0x170003D3 RID: 979
		public PortalHandle this[int index]
		{
			get
			{
				return this.handles[index];
			}
			set
			{
				this.handles[index] = value;
			}
		}

		// Token: 0x06002A19 RID: 10777 RVA: 0x00139240 File Offset: 0x00137440
		public IEnumerator<PortalHandle> GetEnumerator()
		{
			int num;
			for (int i = 0; i < (int)this.count; i = num + 1)
			{
				yield return this[i];
				num = i;
			}
			yield break;
		}

		// Token: 0x06002A1A RID: 10778 RVA: 0x00139254 File Offset: 0x00137454
		IEnumerator IEnumerable.GetEnumerator()
		{
			return this.GetEnumerator();
		}

		// Token: 0x06002A1B RID: 10779 RVA: 0x0013925C File Offset: 0x0013745C
		private int ComputeHashCode()
		{
			if (this.count <= 0)
			{
				return 0;
			}
			int num = 17;
			num = num * 31 + this.count.GetHashCode();
			for (int i = 0; i < (int)this.count; i++)
			{
				PortalHandle portalHandle = this.handles[i];
				num = num * 31 + portalHandle.GetHashCode();
			}
			return num;
		}

		// Token: 0x06002A1C RID: 10780 RVA: 0x001392BA File Offset: 0x001374BA
		public override int GetHashCode()
		{
			return this.ComputeHashCode();
		}

		// Token: 0x06002A1D RID: 10781 RVA: 0x001392C4 File Offset: 0x001374C4
		public bool Equals(PortalHandleSequence other)
		{
			if (this.count != other.count)
			{
				return false;
			}
			if (this.count <= 0)
			{
				return true;
			}
			for (int i = 0; i < (int)this.count; i++)
			{
				if (!EqualityComparer<PortalHandle>.Default.Equals(this[i], other[i]))
				{
					return false;
				}
			}
			return true;
		}

		// Token: 0x06002A1E RID: 10782 RVA: 0x0013931C File Offset: 0x0013751C
		public override bool Equals(object obj)
		{
			if (obj is PortalHandleSequence)
			{
				PortalHandleSequence other = (PortalHandleSequence)obj;
				return this.Equals(other);
			}
			return false;
		}

		// Token: 0x06002A1F RID: 10783 RVA: 0x00139341 File Offset: 0x00137541
		public static bool operator ==(PortalHandleSequence left, PortalHandleSequence right)
		{
			return left.Equals(right);
		}

		// Token: 0x06002A20 RID: 10784 RVA: 0x0013934B File Offset: 0x0013754B
		public static bool operator !=(PortalHandleSequence left, PortalHandleSequence right)
		{
			return !left.Equals(right);
		}

		// Token: 0x06002A21 RID: 10785 RVA: 0x00139358 File Offset: 0x00137558
		public bool Equals(PortalHandle other)
		{
			return this.count == 1 && this.handles[0].Equals(other);
		}

		// Token: 0x06002A22 RID: 10786 RVA: 0x00139378 File Offset: 0x00137578
		public bool Equals(PortalTraversalV2[] other)
		{
			if (other == null || other.Length != (int)this.count)
			{
				return false;
			}
			for (int i = 0; i < (int)this.count; i++)
			{
				if (this[i] != other[i].portalHandle)
				{
					return false;
				}
			}
			return true;
		}

		// Token: 0x06002A23 RID: 10787 RVA: 0x001393C3 File Offset: 0x001375C3
		public static bool operator ==(PortalHandleSequence left, PortalTraversalV2[] right)
		{
			if (right != null)
			{
				return left.Equals(right);
			}
			return left.IsEmpty;
		}

		// Token: 0x06002A24 RID: 10788 RVA: 0x001393D8 File Offset: 0x001375D8
		public static bool operator !=(PortalHandleSequence left, PortalTraversalV2[] right)
		{
			if (right != null)
			{
				return !left.Equals(right);
			}
			return !left.IsEmpty;
		}

		// Token: 0x06002A25 RID: 10789 RVA: 0x001393F3 File Offset: 0x001375F3
		public override string ToString()
		{
			if (!this.IsEmpty)
			{
				return string.Format("Count: {0}, Handles: [{1}]", this.Count, string.Join<PortalHandle>(", ", this));
			}
			return "Empty";
		}

		// Token: 0x0400343A RID: 13370
		private readonly PortalHandle[] handles;

		// Token: 0x0400343B RID: 13371
		private readonly byte count;

		// Token: 0x0400343C RID: 13372
		public static readonly PortalHandleSequence Empty;
	}
}
