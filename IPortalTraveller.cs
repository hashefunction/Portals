using System;
using UnityEngine;

namespace ULTRAKILL.Portal
{
	// Token: 0x020006D4 RID: 1748
	public interface IPortalTraveller
	{
		// Token: 0x170003D6 RID: 982
		// (get) Token: 0x06002A31 RID: 10801
		int id { get; }

		// Token: 0x170003D7 RID: 983
		// (get) Token: 0x06002A32 RID: 10802
		PortalTravellerType travellerType { get; }

		// Token: 0x170003D8 RID: 984
		// (get) Token: 0x06002A33 RID: 10803
		Vector3 travellerPosition { get; }

		// Token: 0x170003D9 RID: 985
		// (get) Token: 0x06002A34 RID: 10804
		Vector3 travellerVelocity { get; }

		// Token: 0x06002A35 RID: 10805
		bool? OnTravel(PortalTravelDetails details);

		// Token: 0x06002A36 RID: 10806
		void OnTeleportBlocked(PortalTravelDetails details);
	}
}
