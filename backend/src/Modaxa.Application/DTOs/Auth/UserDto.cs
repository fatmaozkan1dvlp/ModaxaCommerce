using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.DTOs.Auth
{
    public class UserDto
    {
        public Guid Id { get; set; }

        public string FirstName { get; set; } = string.Empty;

        public string LastName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public bool EmailConfirmed { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
