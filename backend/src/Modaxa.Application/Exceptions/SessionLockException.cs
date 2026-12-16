using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Exceptions
{
    public class SessionLockException : Exception
    {
        public SessionLockException(string message)
            : base(message)
        {
        }
    }
}
