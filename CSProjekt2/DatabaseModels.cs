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

 
        public virtual ICollection<Product> Products { get; set; }
    }

]
    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int Quantity { get; set; } 
        public decimal Price { get; set; }

    
        public int CategoryId { get; set; }


        public virtual ProductCategory Category { get; set; }


        public virtual ICollection<SalesHistory> Sales { get; set; }
    }

    public class SalesHistory
    {
        public int Id { get; set; }


        public int ProductId { get; set; }
        public int Quantity { get; set; } 


        public virtual Product Product { get; set; }
    }


    public class InventoryDbContext : DbContext
    {
     
        public DbSet<Product> Products { get; set; }
        public DbSet<ProductCategory> Categories { get; set; }
        public DbSet<SalesHistory> SalesHistory { get; set; }

 
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
 
            optionsBuilder.UseSqlite("Data Source=inventory.db");
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
    
            modelBuilder.Entity<ProductCategory>()
                .HasMany(c => c.Products)     
                .WithOne(p => p.Category)   
                .HasForeignKey(p => p.CategoryId); 

      
            modelBuilder.Entity<Product>()
                .HasMany(p => p.Sales)       
                .WithOne(v => v.Product)    
                .HasForeignKey(v => v.ProductId); 
        }
    }
}
