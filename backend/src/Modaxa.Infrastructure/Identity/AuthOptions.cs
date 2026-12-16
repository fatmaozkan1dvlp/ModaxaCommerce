using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Infrastructure.Identity
{
    public class AuthOptions
    {
        public const string SectionName = "Auth";

        public string FrontendBaseUrl { get; set; } = string.Empty;
    }
}
