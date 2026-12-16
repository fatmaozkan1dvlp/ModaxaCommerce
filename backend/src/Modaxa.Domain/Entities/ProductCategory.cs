using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Domain.Entities
{
    public class ProductCategory
    {
        public Guid WorkspaceId { get; set; }

        public Guid ProductId { get; set; }

        public Product Product { get; set; } = null!;

        public Guid CategoryId { get; set; }

        public Category Category { get; set; } = null!;
    }
}
