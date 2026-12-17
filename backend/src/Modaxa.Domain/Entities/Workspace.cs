using Modaxa.Domain.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Domain.Entities
{
    public class Workspace : BaseEntity
    {
        public string Name { get; set; } = string.Empty;

        public string Slug { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public ICollection<WorkspaceMember> Members { get; set; }
            = new List<WorkspaceMember>();

        public ICollection<Product> Products { get; set; }
            = new List<Product>();

        public ICollection<Category> Categories { get; set; }
            = new List<Category>();

        public ICollection<Store> Stores { get; set; }
            = new List<Store>();

    }
}
