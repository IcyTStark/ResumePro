using System.Collections.Generic;

namespace Nukebox.Games.API.Core.Models
{
    [System.Serializable]
    public class ApiResponse<T> where T : class
    {
        public T Data { get; set; }
        public int StatusCode { get; set; }
        public Dictionary<string, string> Headers { get; set; }
        public bool IsSuccess => StatusCode >= 200 && StatusCode < 300;

        public ApiResponse()
        {
            Headers = new Dictionary<string, string>();
        }
    }
}
