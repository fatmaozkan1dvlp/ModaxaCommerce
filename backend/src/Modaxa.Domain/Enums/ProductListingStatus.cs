using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Domain.Enums
{
    public enum ProductListingStatus
    {
        Draft = 0,
        Pending = 1,
        Publishing = 2,
        Published = 3,
        Failed = 4,
        Archived = 5,
        RequiresReview = 6
    }
}
