using System;
using System.Collections.Generic;
using System.Text;
using Modaxa.Domain.Common;

namespace Modaxa.Domain.Entities
{
    public class Category : BaseEntity
    {
        public string Name { get; set; } = string.Empty;

        public string? ShopierCategoryId { get; set; }

        public int Placement { get; set; }

        // Mevcut ilişki (geçici)
        public ICollection<Product> Products
        { get; set; } = new List<Product>();

        // Çoklu kategori ilişkisi
        public ICollection<ProductCategory> ProductCategories
        { get; set; } = new List<ProductCategory>();
    }
}
