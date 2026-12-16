using Modaxa.Domain.Common;
using Modaxa.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Domain.Entities
{
    public class WorkspaceMember : BaseEntity
    {
        public Guid WorkspaceId { get; set; }

        public Workspace Workspace { get; set; } = null!;

        public Guid UserId { get; set; }

        public WorkspaceRole Role { get; set; }
            = WorkspaceRole.Member;

        public bool IsActive { get; set; } = true;
    }
}
