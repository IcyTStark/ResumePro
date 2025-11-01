using System;
using Nukebox.Games.API.Core.Models.Enums;

namespace Nukebox.Games.API.Core.Exceptions
{
    [System.Serializable]
    public class ApiException : Exception
    {
        public int StatusCode { get; }
        public ErrorType Type { get; }
        public string Details { get; }

        public ApiException(string message, ErrorType type, int statusCode = 0, Exception innerException = null)
            : base(message, innerException)
        {
            Type = type;
            StatusCode = statusCode;
        }
    }
}
