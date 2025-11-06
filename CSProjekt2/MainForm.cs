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
        // The DbContext instance for all database operations on this form.
        private InventoryDbContext _context;

        public MainForm()
        {
            InitializeComponent();
            _context = new InventoryDbContext();
        }

        /// <summary>
        /// Main entry point when the form loads.
        /// Uses async void, which is standard for top-level event handlers.
        /// </summary>
        private async void MainForm_Load(object sender, EventArgs e)
        {
            lblStatus.Text = "Initializing database...";
            try
            {
                // Ensure the database file and schema are created.
                await _context.Database.EnsureCreatedAsync();

                // Load all data into the UI.
                await RefreshAllDataAsync();

                lblStatus.Text = "Ready.";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to initialize database: {ex.Message}", "Fatal Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                lblStatus.Text = "Database Error. Please restart.";
            }
        }

        /// <summary>
        /// A helper method to reload all data in all tabs.
        /// </summary>
        private async Task RefreshAllDataAsync()
        {
            // We run these in sequence.
            await LoadCategoriesAsync();
            await LoadProductsAsync();
            await LoadSalesHistoryAsync();
        }


        //####################################################################
        // CATEGORY MANAGEMENT (Tab: "Manage Categories")
        //####################################################################

        /// <summary>
        /// Handles adding a new product category.
        /// </summary>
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

                // Refresh the category list in the grid and the combo box
                await LoadCategoriesAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error adding category: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// (Async Task) Loads categories into the 'Manage Categories' grid
        /// AND the 'Add Product' combo box.
        /// </summary>
        private async Task LoadCategoriesAsync()
        {
            lblStatus.Text = "Loading categories...";
            try
            {
                var categories = await _context.Categories.ToListAsync();

                // 1. Load the grid view
                dgvCategories.DataSource = categories;

                // 2. Load the combo box on the "Add Product" tab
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

        //####################################################################
        // PRODUCT MANAGEMENT (Tab: "Add Product")
        //####################################################################

        /// <summary>
        /// Handles adding a new product.
        /// </summary>
        private async void btnAddNewProduct_Click(object sender, EventArgs e)
        {
            // --- Validation ---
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

                // Clear the form
                txtProductName.Clear();
                numProductPrice.Value = 0.01m;
                numProductQuantity.Value = 0;

                // Refresh the main product grid
                await LoadProductsAsync();
                // Switch to the stock tab
                tabControlMain.SelectedTab = tabPageStock;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error adding product: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        //####################################################################
        // STOCK MANAGEMENT (Tab: "Stock Management")
        //####################################################################

        /// <summary>
        /// (Async Task) Loads all products with their category names into the main grid.
        /// </summary>
        private async Task LoadProductsAsync()
        {
            lblStatus.Text = "Loading products...";
            try
            {
                // Use Include() to load the related Category.
                // Use Select() to create a custom "view" for the grid.
                var products = await _context.Products
                    .Include(p => p.Category) // Eager loading
                    .Select(p => new
                    {
                        // This anonymous object defines the grid columns
                        p.Id,
                        p.Name,
                        Category = p.Category.Name, // Get name from related entity
                        p.Quantity,
                        p.Price
                    })
                    .ToListAsync();

                dgvProducts.DataSource = products;

                // Auto-size columns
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

        /// <summary>
        /// Helper to get the ID of the currently selected product.
        /// </summary>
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

        /// <summary>
        /// Handles the "Buy" button (adds stock).
        /// </summary>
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
                await LoadProductsAsync(); // Refresh grid
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error buying stock: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Handles the "Sell" button (removes stock, adds to history).
        /// </summary>
        private async void btnSellProduct_Click(object sender, EventArgs e)
        {
            if (!GetSelectedProductId(out int productId))
                return;

            int quantityToSell = (int)numBuySellQuantity.Value;

            // Use a transaction to ensure atomicity
            // (Either both operations succeed, or both fail)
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

                    // 1. Decrease stock
                    product.Quantity -= quantityToSell;

                    // 2. Add to sales history
                    var sale = new SalesHistory
                    {
                        ProductId = productId,
                        Quantity = quantityToSell
                    };
                    _context.SalesHistory.Add(sale);

                    // Save both changes to the database
                    await _context.SaveChangesAsync();

                    // Commit the transaction
                    await transaction.CommitAsync();

                    lblStatus.Text = $"Sold {quantityToSell} of '{product.Name}'.";

                    // Refresh both affected grids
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

        //####################################################################
        // SALES HISTORY (Tab: "Sales History")
        //####################################################################

        /// <summary>
        /// (Async Task) Loads the sales history, including Product and Category names.
        /// This meets the final requirement.
        /// </summary>
        private async Task LoadSalesHistoryAsync()
        {
            lblStatus.Text = "Loading sales history...";
            try
            {
                // This query navigates: SalesHistory -> Product -> Category
                var history = await _context.SalesHistory
                    .Include(s => s.Product)        // Get the related Product
                        .ThenInclude(p => p.Category) // From that Product, get its Category
                    .Select(s => new
                    {
                        // This anonymous object defines the grid columns
                        SaleId = s.Id,
                        ProductName = s.Product.Name,
                        CategoryName = s.Product.Category.Name, // Requirement fulfilled!
                        QuantitySold = s.Quantity
                    })
                    .ToListAsync();

                dgvSalesHistory.DataSource = history;

                // Auto-size columns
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

        /// <summary>
        /// Manual refresh button for the history tab.
        /// </summary>
        private async void btnRefreshHistory_Click(object sender, EventArgs e)
        {
            await LoadSalesHistoryAsync();
        }

        /// <summary>
        /// Ensures the DbContext is disposed when the form is closed.
        /// </summary>
        private void MainForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            _context?.Dispose();
        }
    }
}
