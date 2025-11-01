using Nukebox.Games.Playfab.Enum;
using System.Collections.Generic;

namespace Nukebox.Games.Playfab.Model
{
    /// <summary>
    /// Account upgrade information for UI
    /// </summary>
    public class AccountUpgradeInfo
    {
        public bool CanUpgrade { get; set; }
        public List<AuthProvider> AvailableProviders { get; set; } = new List<AuthProvider>();
        public AuthProvider CurrentProvider { get; set; }
        public bool IsAnonymous { get; set; }
    }
}
