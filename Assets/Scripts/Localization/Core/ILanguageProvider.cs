using System;

namespace Nukebox.Games.Localization.Core
{
    public interface ILanguageProvider
    {
        Language CurrentLanguage { get; }
        void SetLanguage(Language language);
        event Action OnLanguageChanged;
    }
}
