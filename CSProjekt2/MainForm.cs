using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CSProjekt2
{
    public partial class MainForm : Form
    {
     
        private InventoryDbContext _context;

        public MainForm()
        {
            InitializeComponent();
            _context = new InventoryDbContext();
        }

     
        private async void MainForm_Load(object sender, EventArgs e)
        {
            lblStatus.Text = "Initializing database...";
            try
            {
      
                await _context.Database.EnsureCreatedAsync();

           
                await RefreshAllDataAsync();

                lblStatus.Text = "Ready.";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to initialize database: {ex.Message}", "Fatal Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                lblStatus.Text = "Database Error. Please restart.";
            }
        }

    
        private async Task RefreshAllDataAsync()
        {
        
            await LoadCategoriesAsync();
            await LoadProductsAsync();
            await LoadSalesHistoryAsync();
        }


        private async void btnAddNewCategory_Click(object sender, EventArgs e)
        {
            string categoryName = txtCategoryName.Text.Trim();
            if (string.IsNullOrWhiteSpace(categoryName))
            {
                MessageBox.Show("Please enter a category name.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var newCategory = new ProductCategory { Name = categoryName };
                _context.Categories.Add(newCategory);
                await _context.SaveChangesAsync();

                lblStatus.Text = $"Category '{categoryName}' added.";
                txtCategoryName.Clear();

        
                await LoadCategoriesAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error adding category: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task LoadCategoriesAsync()
        {
            lblStatus.Text = "Loading categories...";
            try
            {
                var categories = await _context.Categories.ToListAsync();

       
                dgvCategories.DataSource = categories;

     
                cmbProductCategory.DataSource = categories;
                cmbProductCategory.DisplayMember = "Name";
                cmbProductCategory.ValueMember = "Id";

                lblStatus.Text = "Categories loaded.";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading categories: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void btnAddNewProduct_Click(object sender, EventArgs e)
        {
        
            if (string.IsNullOrWhiteSpace(txtProductName.Text))
            {
                MessageBox.Show("Please enter a product name.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (cmbProductCategory.SelectedValue == null)
            {
                MessageBox.Show("Please select a category.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var newProduct = new Product
                {
                    Name = txtProductName.Text.Trim(),
                    Price = numProductPrice.Value,
                    Quantity = (int)numProductQuantity.Value,
                    CategoryId = (int)cmbProductCategory.SelectedValue
                };

                _context.Products.Add(newProduct);
                await _context.SaveChangesAsync();

                lblStatus.Text = $"Product '{newProduct.Name}' added.";

      
                txtProductName.Clear();
                numProductPrice.Value = 0.01m;
                numProductQuantity.Value = 0;

      
                await LoadProductsAsync();
    
                tabControlMain.SelectedTab = tabPageStock;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error adding product: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task LoadProductsAsync()
        {
            lblStatus.Text = "Loading products...";
            try
            {
          
                var products = await _context.Products
                    .Include(p => p.Category) // Eager loading
                    .Select(p => new
                    {
                
                        p.Id,
                        p.Name,
                        Category = p.Category.Name, 
                        p.Quantity,
                        p.Price
                    })
                    .ToListAsync();

                dgvProducts.DataSource = products;

      
                dgvProducts.Columns["Id"].Width = 40;
                dgvProducts.Columns["Name"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                dgvProducts.Columns["Category"].Width = 120;
                dgvProducts.Columns["Quantity"].Width = 60;
                dgvProducts.Columns["Price"].Width = 70;


                lblStatus.Text = "Products loaded.";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading products: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool GetSelectedProductId(out int productId)
        {
            productId = 0;
            if (dgvProducts.CurrentRow == null)
            {
                MessageBox.Show("Please select a product from the grid first.", "No Product Selected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            productId = (int)dgvProducts.CurrentRow.Cells["Id"].Value;
            return true;
        }

        private async void btnBuyStock_Click(object sender, EventArgs e)
        {
            if (!GetSelectedProductId(out int productId))
                return;

            int quantityToBuy = (int)numBuySellQuantity.Value;

            try
            {
                var product = await _context.Products.FindAsync(productId);
                if (product == null)
                {
                    MessageBox.Show("Product not found.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                product.Quantity += quantityToBuy;
                await _context.SaveChangesAsync();

                lblStatus.Text = $"Added {quantityToBuy} to '{product.Name}'. New stock: {product.Quantity}";
                await LoadProductsAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error buying stock: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void btnSellProduct_Click(object sender, EventArgs e)
        {
            if (!GetSelectedProductId(out int productId))
                return;

            int quantityToSell = (int)numBuySellQuantity.Value;

       
            using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                try
                {
                    var product = await _context.Products.FindAsync(productId);
                    if (product == null)
                    {
                        MessageBox.Show("Product not found.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        await transaction.RollbackAsync();
                        return;
                    }

                    if (product.Quantity < quantityToSell)
                    {
                        MessageBox.Show($"Not enough stock for '{product.Name}'. Available: {product.Quantity}", "Stock Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        await transaction.RollbackAsync();
                        return;
                    }

               
                    product.Quantity -= quantityToSell;

          
                    var sale = new SalesHistory
                    {
                        ProductId = productId,
                        Quantity = quantityToSell
                    };
                    _context.SalesHistory.Add(sale);

            
                    await _context.SaveChangesAsync();

       
                    await transaction.CommitAsync();

                    lblStatus.Text = $"Sold {quantityToSell} of '{product.Name}'.";

        
                    await LoadProductsAsync();
                    await LoadSalesHistoryAsync();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error during sale: {ex.Message}", "Transaction Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    await transaction.RollbackAsync();
                }
            }
        }

        private async Task LoadSalesHistoryAsync()
        {
            lblStatus.Text = "Loading sales history...";
            try
            {
       
                var history = await _context.SalesHistory
                    .Include(s => s.Product)    
                        .ThenInclude(p => p.Category) 
                    .Select(s => new
                    {
                      
                        SaleId = s.Id,
                        ProductName = s.Product.Name,
                        CategoryName = s.Product.Category.Name, 
                        QuantitySold = s.Quantity
                    })
                    .ToListAsync();

                dgvSalesHistory.DataSource = history;

        
                dgvSalesHistory.Columns["SaleId"].Width = 50;
                dgvSalesHistory.Columns["ProductName"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                dgvSalesHistory.Columns["CategoryName"].Width = 140;
                dgvSalesHistory.Columns["QuantitySold"].Width = 80;

                lblStatus.Text = "Sales history loaded.";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading sales history: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }


        private async void btnRefreshHistory_Click(object sender, EventArgs e)
        {
            await LoadSalesHistoryAsync();
        }

   
        private void MainForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            _context?.Dispose();
        }
    }
}
