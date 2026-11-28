using System;

namespace AwqatSalaat.Services.AlAdhan
{
    public class AlAdhanApiException : Exception
    {
        public AlAdhanApiException(string message) : base(message) { }
    }
}