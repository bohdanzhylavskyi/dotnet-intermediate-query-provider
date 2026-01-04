using CustomLinqProvider.Entities;
using CustomLinqProvider.EntitySet;
using System.Linq.Expressions;

using Microsoft.Extensions.Configuration;

namespace CustomLinqProvider
{
    internal class Program
    {
        static void Main(string[] args)
        {
            var connectionString = ResolveConnectionString();

            var provider = new EntitySetQueryProvider(connectionString);
            var products = new EntitySet<Product>(provider);

            ShowAllFruits(products);
            ShowAllExpensiveElectronicProducts(products);
        }

        private static void ShowAllFruits(EntitySet<Product> products)
        {
            var fruits = products
                .Where(p => p.Type == "Fruit")
                .ToList();

            // select is not supported by custom IQueriable yet, so we are selecting from list
            var fruitNames = fruits.Select(f => f.Name)
                                   .ToArray();

            Console.WriteLine($"Fruits: {StringifyArray(fruitNames)}");
        }

        private static void ShowAllExpensiveElectronicProducts(EntitySet<Product> products)
        {
            var targetPrice = 500;
            var selectedProducts = products
                .Where(p => p.Type == "Electronics" && p.UnitPrice > (double) targetPrice)
                .ToList();

            // select is not supported by custom IQueriable yet, so we are selecting from list
            var selectedProductsNames = selectedProducts.Select(f => f.Name)
                                                        .ToArray();

            Console.WriteLine($"Expensive electronic products (UnitPrice > {targetPrice}): {StringifyArray(selectedProductsNames)}");
        }

        private static string StringifyArray(object[] arr)
        {
            return "['" + string.Join("', '", arr) + "']";
        }

        private static string ResolveConnectionString()
        {
            var config = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false)
                .Build();

            string connectionString = config.GetConnectionString("MyDb");

            return connectionString;
        }
    }
}
