using System.Collections.Generic;
using Nukebox.Games.API.Core.Models.Enums;

namespace Nukebox.Games.API.Core.Models
{
    [System.Serializable]
    public class ApiRequest<T> where T : class
    {
        public string Endpoint { get; set; }
        public HttpMethod Method { get; set; }
        public T Data { get; set; }
        public Dictionary<string, string> Headers { get; set; }
        public float? TimeoutOverride { get; set; }

        public ApiRequest()
        {
            Headers = new Dictionary<string, string>();
            Method = HttpMethod.POST;
        }
    }
}
