// EditInvoice.cs
using Sales_System.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Windows.Forms;

namespace Sales_System
{
    public partial class EditInvoice : Form
    {
        private List<Product> products = new List<Product>();
        private string currentInvNo;

        public EditInvoice(string invNo)
        {
            InitializeComponent();
            currentInvNo = invNo;
        }

        private void EditInvoice_Load(object sender, EventArgs e)
        {
            dtpSalesDate.Value = DateTime.Today;
            LoadInvoiceData();
            txtProductName.Focus();
        }

        private void LoadInvoiceData()
        {
            try
            {
                string query = "EXEC sp_GetInvoiceReport @InvoiceNo";
                SqlParameter[] parameters = { new SqlParameter("@InvoiceNo", currentInvNo) };

                DataSet ds = DAL.DatabaseHelper.GetDataSet(query, CommandType.Text, parameters);

                if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
                {
                    MessageBox.Show("Invoice not found.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    this.Close();
                    return;
                }

                // Header table
                DataRow header = ds.Tables[0].Rows[0];
                txtCustomerName.Text = header["CustomerName"].ToString();
                txtAddress.Text = header["Address"].ToString();
                txtTel.Text = header["Tel"].ToString();
                cmbSalesType.SelectedItem = header["SalesType"].ToString();
                dtpSalesDate.Value = Convert.ToDateTime(header["SalesDate"]);

                // Clear and load line items
                products.Clear();
                if (ds.Tables.Count > 1 && ds.Tables[1].Rows.Count > 0)
                {
                    foreach (DataRow row in ds.Tables[1].Rows)
                    {
                        products.Add(new Product
                        {
                            ProductName = row["ProductName"].ToString(),
                            Quantity = Convert.ToDecimal(row["Quantity"]),
                            UnitPrice = Convert.ToDecimal(row["UnitPrice"]),
                            Total = Convert.ToDecimal(row["LineTotal"])
                        });
                    }
                }

                UpdateProductGrid();
                UpdateTotalAmount();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading invoice: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                this.Close();
            }
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtProductName.Text))
                {
                    MessageBox.Show("Please enter product name", "Validation Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtProductName.Focus();
                    return;
                }

                if (string.IsNullOrWhiteSpace(txtQuantity.Text) ||
                    !int.TryParse(txtQuantity.Text, out int quantity) || quantity <= 0)
                {
                    MessageBox.Show("Please enter a valid positive integer quantity", "Validation Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtQuantity.Focus();
                    return;
                }

                if (string.IsNullOrWhiteSpace(txtUnitPrice.Text) ||
                    !decimal.TryParse(txtUnitPrice.Text, out decimal unitPrice) || unitPrice <= 0)
                {
                    MessageBox.Show("Please enter a valid positive unit price", "Validation Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtUnitPrice.Focus();
                    return;
                }

                decimal total = quantity * unitPrice;

                var product = new Product
                {
                    ProductName = txtProductName.Text.Trim(),
                    Quantity = quantity,
                    UnitPrice = unitPrice,
                    Total = total
                };

                products.Add(product);
                UpdateProductGrid();

                txtProductName.Clear();
                txtQuantity.Clear();
                txtUnitPrice.Clear();
                txtProductName.Focus();

                UpdateTotalAmount();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error adding product: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateProductGrid()
        {
            dgvProducts.Rows.Clear();
            foreach (var product in products)
            {
                dgvProducts.Rows.Add(
                    product.ProductName,
                    product.Quantity,
                    product.UnitPrice.ToString("N2"),
                    product.Total.ToString("N2")
                );
            }
        }

        private void UpdateTotalAmount()
        {
            decimal totalAmount = products.Sum(p => p.Total);
            txtTotalAmount.Text = totalAmount.ToString("N2");
        }

        private void btnDeleteProduct_Click(object sender, EventArgs e)
        {
            if (dgvProducts.SelectedRows.Count == 0)
            {
                MessageBox.Show("Please select a product to delete", "Information",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                DialogResult result = MessageBox.Show(
                    "Are you sure you want to delete this product?",
                    "Confirmation",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (result == DialogResult.Yes)
                {
                    int selectedIndex = dgvProducts.SelectedRows[0].Index;
                    if (selectedIndex >= 0 && selectedIndex < products.Count)
                    {
                        products.RemoveAt(selectedIndex);
                        UpdateProductGrid();
                        UpdateTotalAmount();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error deleting product: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnSaveInvoice_Click(object sender, EventArgs e)
        {
            try
            {
                if (products.Count == 0)
                {
                    MessageBox.Show("Please add at least one product", "Validation Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(txtCustomerName.Text))
                {
                    MessageBox.Show("Please enter customer name", "Validation Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtCustomerName.Focus();
                    return;
                }

                if (string.IsNullOrWhiteSpace(txtAddress.Text))
                {
                    MessageBox.Show("Please enter address", "Validation Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtAddress.Focus();
                    return;
                }

                if (string.IsNullOrWhiteSpace(cmbSalesType.Text))
                {
                    MessageBox.Show("Please select sales type", "Validation Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    cmbSalesType.Focus();
                    return;
                }

                if (decimal.Parse(txtTotalAmount.Text) <= 0)
                {
                    MessageBox.Show("Total amount must be greater than zero", "Validation Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Create line items table
                DataTable lineItems = new DataTable();
                lineItems.Columns.Add("ProductName", typeof(string));
                lineItems.Columns.Add("Quantity", typeof(decimal));
                lineItems.Columns.Add("UnitPrice", typeof(decimal));

                foreach (var product in products)
                {
                    lineItems.Rows.Add(product.ProductName, product.Quantity, product.UnitPrice);
                }

                SqlParameter[] parameters = new SqlParameter[]
                {
                    new SqlParameter("@InvNo", currentInvNo),
                    new SqlParameter("@SalesDate", dtpSalesDate.Value.Date),
                    new SqlParameter("@CustomerName", txtCustomerName.Text.Trim()),
                    new SqlParameter("@Address", txtAddress.Text.Trim()),
                    new SqlParameter("@Tel", txtTel.Text.Trim()),
                    new SqlParameter("@SalesType", cmbSalesType.Text),
                    new SqlParameter("@LineItems", SqlDbType.Structured)
                    {
                        TypeName = "dbo.InvoiceLineItemsType",
                        Value = lineItems
                    }
                };

                string query = "EXEC sp_UpdateInvoice @InvNo, @SalesDate, @CustomerName, @Address, @Tel, @SalesType, @LineItems";

                DAL.DatabaseHelper.ExecuteNonQuery(query, CommandType.Text, parameters);

                MessageBox.Show("Invoice updated successfully!", "Success",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (SqlException sqlEx)
            {
                MessageBox.Show($"Database error: {sqlEx.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error updating invoice: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}