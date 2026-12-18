using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SemesterProject
{
    internal class Product
    {
        public int ProductId { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string Category { get; set; }
        public float Price { get; set; }

        public Product(string name, string category, float price, string description, int productId = 0)
        {
            ProductId = productId;
            Name = name;
            Category = category;
            Price = price;
            Description = description ?? string.Empty;
        }

        public override string ToString()
        {
            if (string.IsNullOrEmpty(Description))
            {
                return $"Name: {Name}\nDescription: No Description Entered.\nCategory: {Category}\nPrice: {Price:C}\n";
            }
            else
            {
                return $"Name: {Name}\nDescription: {Description}\nCategory: {Category}\nPrice: {Price:C}\n";
            }
        }
    }
}