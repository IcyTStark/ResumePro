using System.Collections.Generic;

namespace Nukebox.Games.Localization.Core
{
    public interface ILocalizationLoader
    {
        Dictionary<string, string> Load(Language language);
    }
}
