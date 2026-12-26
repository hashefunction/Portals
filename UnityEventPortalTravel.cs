using System;
using UnityEngine.Events;

namespace ULTRAKILL.Portal
{
	// Token: 0x02000713 RID: 1811
	[Serializable]
	public sealed class UnityEventPortalTravel : UnityEvent<IPortalTraveller, PortalTravelDetails>
	{
	}
}
