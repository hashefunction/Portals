using System;

namespace ULTRAKILL.Portal
{
	// Token: 0x020006CA RID: 1738
	public static class PortalTravellerTypeExtensions
	{
		// Token: 0x060029E1 RID: 10721 RVA: 0x00137EFC File Offset: 0x001360FC
		public static PortalTravellerFlags ToFlags(this PortalTravellerType type)
		{
			PortalTravellerFlags result;
			switch (type)
			{
			case PortalTravellerType.PLAYER:
				result = PortalTravellerFlags.Player;
				break;
			case PortalTravellerType.PLAYER_PROJECTILE:
				result = PortalTravellerFlags.PlayerProjectile;
				break;
			case PortalTravellerType.ENEMY:
				result = PortalTravellerFlags.Enemy;
				break;
			case PortalTravellerType.ENEMY_PROJECTILE:
				result = PortalTravellerFlags.EnemyProjectile;
				break;
			case PortalTravellerType.OTHER:
				result = PortalTravellerFlags.Other;
				break;
			default:
				result = PortalTravellerFlags.None;
				break;
			}
			return result;
		}
	}
}
