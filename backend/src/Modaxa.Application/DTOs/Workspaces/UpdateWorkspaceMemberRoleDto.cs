using Modaxa.Domain.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Modaxa.Application.DTOs.Workspaces
{
    public class UpdateWorkspaceMemberRoleDto
    {
        [EnumDataType(typeof(WorkspaceRole))]
        public WorkspaceRole Role { get; set; }
    }
}
