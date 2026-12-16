using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Domain.Enums
{
    public enum WorkspacePermission
    {
        ViewWorkspace = 1,
        ManageWorkspace = 2,
        ViewMembers = 3,
        ManageMembers = 4,

        ViewProducts = 10,
        ManageProducts = 11,
        PublishProducts = 12,

        ViewCategories = 20,
        ManageCategories = 21,

        ViewStores = 30,
        ManageStores = 31,

        ViewOrders = 40,
        ManageOrders = 41,

        ManageBilling = 50
    }
}
