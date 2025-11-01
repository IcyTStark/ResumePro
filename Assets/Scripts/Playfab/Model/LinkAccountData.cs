using Nukebox.Games.Playfab.Enum;

namespace Nukebox.Games.Playfab.Model
{
    /// <summary>
    /// Account linking data
    /// </summary>
    public class LinkAccountData
    {
        public string Identifier { get; set; } // email, studio ID, etc.
        public string Password { get; set; } // if needed
        public string AccessToken { get; set; } // for social providers
        public AuthProvider TargetProvider { get; set; }
    }
}
