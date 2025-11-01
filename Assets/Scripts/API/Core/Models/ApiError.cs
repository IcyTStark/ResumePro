using Nukebox.Games.API.Core.Models.Enums;
using System;

namespace Nukebox.Games.API.Core.Models
{
    [Serializable]
    public class ApiError
    {
        public int StatusCode { get; set; }
        public string Message { get; set; }
        public string Details { get; set; }
        public ErrorType Type { get; set; }
        public Exception InnerException { get; set; }
    }
}
