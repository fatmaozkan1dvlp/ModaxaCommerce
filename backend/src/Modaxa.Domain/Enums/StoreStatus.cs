using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Domain.Enums
{
    public enum StoreStatus
    {
        PendingConnection = 1,
        Connected = 2,
        Disconnected = 3,
        ConnectionError = 4
    }
}
