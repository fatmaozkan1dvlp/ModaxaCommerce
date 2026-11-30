using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.DTOs.Categories
{
    public class CategoryDto
    {
        public Guid Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string? ShopierCategoryId { get; set; }

        public int Placement { get; set; }
    }
}
