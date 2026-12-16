using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Modaxa.Application.DTOs.Workspaces
{
    public class CreateWorkspaceDto
    {
        [Required]
        [StringLength(150, MinimumLength = 2)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 3)]
        [RegularExpression(
            @"^[a-z0-9]+(?:-[a-z0-9]+)*$",
            ErrorMessage = "Slug must contain lowercase letters, numbers and hyphens only.")]
        public string Slug { get; set; } = string.Empty;
    }
}
