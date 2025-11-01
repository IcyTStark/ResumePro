using System.Collections.Generic;

namespace Nukebox.Games.API.Core.Interfaces
{
    public interface IApiConfig
    {
        string BaseUrl { get; }
        Dictionary<string, string> DefaultHeaders { get; }
        float RequestTimeout { get; }
        int MaxRetryAttempts { get; }
    }
}
