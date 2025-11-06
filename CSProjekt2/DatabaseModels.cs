using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CSProjekt2
{

    public class ProductCategory
    {
        public int Id { get; set; }
        public string Name { get; set; }

        // Navigation property: One category has many products
        public virtual ICollection<Product> Products { get; set; }
    }

    /// <summary>
    /// Modified Entity: Product
    /// Now includes a link to ProductCategory.
    /// </summary>
    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int Quantity { get; set; } // Current stock
        public decimal Price { get; set; }

        // Foreign Key for ProductCategory
        public int CategoryId { get; set; }

        // Navigation property: A product belongs to one category
        public virtual ProductCategory Category { get; set; }

        // Navigation property: A product can be in many sales
        public virtual ICollection<SalesHistory> Sales { get; set; }
    }

    /// <summary>
    /// New Entity: SalesHistory
    /// </summary>
    public class SalesHistory
    {
        public int Id { get; set; }

        // Foreign Key for Product
        public int ProductId { get; set; }
        public int Quantity { get; set; } // Quantity sold in this transaction

        // Navigation property: A sale entry refers to one product
        public virtual Product Product { get; set; }
    }


    //####################################################################
    // 2. DATABASE CONTEXT
    //####################################################################

    /// <summary>
    /// The DbContext class for interacting with the SQLite database.
    /// </summary>
    public class InventoryDbContext : DbContext
    {
        // Define the tables
        public DbSet<Product> Products { get; set; }
        public DbSet<ProductCategory> Categories { get; set; }
        public DbSet<SalesHistory> SalesHistory { get; set; }

        /// <summary>
        /// Configures the DbContext to use a local SQLite database file.
        /// </summary>
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            // This will create a file named "inventory.db" in the same
            // directory as the executable (e.g., bin/Debug).
            optionsBuilder.UseSqlite("Data Source=inventory.db");
        }

        /// <summary>
        /// Configures the relationships between the entities.
        /// </summary>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Define the One-to-Many relationship: ProductCategory -> Product
            modelBuilder.Entity<ProductCategory>()
                .HasMany(c => c.Products)       // A category has many Products
                .WithOne(p => p.Category)       // Each Product has one Category
                .HasForeignKey(p => p.CategoryId); // The foreign key is CategoryId

            // Define the One-to-Many relationship: Product -> SalesHistory
            modelBuilder.Entity<Product>()
                .HasMany(p => p.Sales)          // A product has many Sales
                .WithOne(v => v.Product)        // Each Sale has one Product
                .HasForeignKey(v => v.ProductId); // The foreign key is ProductId
        }
    }
}
