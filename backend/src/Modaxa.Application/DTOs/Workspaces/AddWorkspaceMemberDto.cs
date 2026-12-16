using Modaxa.Domain.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Modaxa.Application.DTOs.Workspaces
{
    public class AddWorkspaceMemberDto
    {
        [Required]
        [EmailAddress]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;

        [EnumDataType(typeof(WorkspaceRole))]
        public WorkspaceRole Role { get; set; }
            = WorkspaceRole.Member;
    }
}
