using Modaxa.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Domain.Policies
{
    public static class WorkspacePermissionPolicy
    {
        public static bool HasPermission(
            WorkspaceRole role,
            WorkspacePermission permission)
        {
            if (!Enum.IsDefined(permission))
                return false;

            return role switch
            {
                WorkspaceRole.Owner => true,

                WorkspaceRole.Admin => permission is
                    WorkspacePermission.ViewWorkspace or
                    WorkspacePermission.ViewMembers or
                    WorkspacePermission.ManageMembers or
                    WorkspacePermission.ViewProducts or
                    WorkspacePermission.ManageProducts or
                    WorkspacePermission.PublishProducts or
                    WorkspacePermission.ViewCategories or
                    WorkspacePermission.ManageCategories or
                    WorkspacePermission.ViewStores or
                    WorkspacePermission.ManageStores or
                    WorkspacePermission.ViewOrders or
                    WorkspacePermission.ManageOrders,

                WorkspaceRole.Member => permission is
                    WorkspacePermission.ViewWorkspace or
                    WorkspacePermission.ViewMembers or
                    WorkspacePermission.ViewProducts or
                    WorkspacePermission.ManageProducts or
                    WorkspacePermission.PublishProducts or
                    WorkspacePermission.ViewCategories or
                    WorkspacePermission.ManageCategories or
                    WorkspacePermission.ViewStores or
                    WorkspacePermission.ViewOrders,

                WorkspaceRole.Viewer => permission is
                    WorkspacePermission.ViewWorkspace or
                    WorkspacePermission.ViewMembers or
                    WorkspacePermission.ViewProducts or
                    WorkspacePermission.ViewCategories or
                    WorkspacePermission.ViewStores or
                    WorkspacePermission.ViewOrders,

                _ => false
            };
        }
    }
}
