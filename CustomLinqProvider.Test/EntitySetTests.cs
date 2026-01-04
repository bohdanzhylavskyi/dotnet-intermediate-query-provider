using CustomLinqProvider.Entities;
using CustomLinqProvider.EntitySet;
using Microsoft.Extensions.Configuration;

namespace CustomLinqProvider.Test
{
    public class EntitySetTests
    {
        private readonly string _connectionString;
        private readonly EntitySetQueryProvider _provider;
        private readonly EntitySet<Product> _products;


        public EntitySetTests()
        {
            _connectionString = ResolveConnectionString();
            _provider = new EntitySetQueryProvider(_connectionString);
            _products = new EntitySet<Product>(_provider);
        }

        [Fact]
        public void ShowAllFruits_ReturnsOnlyFruits()
        {
            // Act
            var fruits = _products
                .Where(p => p.Type == "Fruit")
                .ToList();

            var fruitNames = fruits.Select(f => f.Name).ToArray();

            // Assert
            Assert.True(fruits.Count >= 2, "There should be at least 2 fruits in the database.");
            Assert.Contains("Apple", fruitNames);
            Assert.Contains("Banana", fruitNames);
        }

        [Fact]
        public void ShowAllExpensiveElectronicProducts_ReturnsCorrectProducts()
        {
            // Arrange
            var products = this._products;
            var targetPrice = 500;

            // Act
            var expensiveElectronics = products
                .Where(p => p.Type == "Electronics" && p.UnitPrice > targetPrice)
                .ToList();

            var names = expensiveElectronics.Select(p => p.Name).ToArray();

            // Assert
            Assert.Equal(2, expensiveElectronics.Count);
            Assert.Contains("Laptop", names);
            Assert.Contains("Smartphone", names);
        }

        private static string ResolveConnectionString()
        {
            var config = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false)
                .Build();

            return config.GetConnectionString("MyDb");
        }
    }
}