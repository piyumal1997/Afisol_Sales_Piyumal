using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Data.SqlClient;
using Sales_System.Models;
using CrystalDecisions.CrystalReports.Engine;
using CrystalDecisions.Shared;
using CrystalDecisions.Windows.Forms;
using System.IO;

namespace Sales_System
{
    public partial class AddInvoice : Form
    {
        private List<Product> products = new List<Product>();
        private int nextInvoiceNumber = 1;

        public AddInvoice()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            dtpSalesDate.Value = DateTime.Today;
            GenerateInvoiceNumber();
            LoadInvoices();
        }

        private void GenerateInvoiceNumber()
        {
            try
            {
                string query = "SELECT ISNULL(MAX(CAST(SUBSTRING(InvNo, 4, LEN(InvNo)) AS INT)), 0) FROM tblSales";

                using (var conn = DAL.DatabaseHelper.GetConnection())
                using (var cmd = new SqlCommand(query, conn))
                {
                    conn.Open();
                    var result = cmd.ExecuteScalar();
                    int lastNumber = Convert.ToInt32(result);
                    nextInvoiceNumber = lastNumber + 1;
                }

                txtInvNo.Text = $"INV{nextInvoiceNumber:D5}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error generating invoice number: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                txtInvNo.Text = $"INV{nextInvoiceNumber:D5}";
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

                if (string.IsNullOrWhiteSpace(txtQuantity.Text) || !decimal.TryParse(txtQuantity.Text, out decimal quantity))
                {
                    MessageBox.Show("Please enter valid quantity", "Validation Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtQuantity.Focus();
                    return;
                }

                if (string.IsNullOrWhiteSpace(txtUnitPrice.Text) || !decimal.TryParse(txtUnitPrice.Text, out decimal unitPrice))
                {
                    MessageBox.Show("Please enter valid unit price", "Validation Error",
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
                    product.UnitPrice,
                    product.Total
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
                    "Are you sure you want to delete this produt?",
                    "Confirmation",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question
                );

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

                // Create DataTable for line items matching the TVP structure
                DataTable lineItems = new DataTable();
                lineItems.Columns.Add("ProductName", typeof(string));
                lineItems.Columns.Add("Quantity", typeof(decimal));
                lineItems.Columns.Add("UnitPrice", typeof(decimal));

                foreach (var product in products)
                {
                    lineItems.Rows.Add(
                        product.ProductName,
                        product.Quantity,
                        product.UnitPrice
                    );
                }

                // Prepare parameters for stored procedure
                SqlParameter[] parameters = new SqlParameter[]
                {
                    new SqlParameter("@InvNo", txtInvNo.Text),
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

                string query = "EXEC sp_AddInvoice @InvNo, @SalesDate, @CustomerName, @Address, @Tel, @SalesType, @LineItems";

                var result = DAL.DatabaseHelper.GetDataTable(query, CommandType.Text, parameters);

                if (result.Rows.Count > 0)
                {
                    MessageBox.Show($"Invoice saved successfully!\nSales ID: {result.Rows[0]["NewSalesID"]}",
                        "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    ResetForm();

                    LoadInvoices();
                }
            }
            catch (SqlException sqlEx)
            {
                MessageBox.Show($"Database error: {sqlEx.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving invoice: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ResetForm()
        {
            
            products.Clear();
            dgvProducts.Rows.Clear();

            txtCustomerName.Clear();
            txtAddress.Clear();
            txtTel.Clear();

            txtProductName.Clear();
            txtQuantity.Clear();
            txtUnitPrice.Clear();

            txtTotalAmount.Text = "0.00";

            GenerateInvoiceNumber();

            cmbSalesType.SelectedIndex = -1;
            dtpSalesDate.Value = DateTime.Today;

            txtCustomerName.Focus();
        }

        private void LoadInvoices()
        {
            try
            {
                string query = @"
                    SELECT 
                        InvNo,
                        SalesDate,
                        Amount,
                        CustomerName
                    FROM tblSales
                    ORDER BY SalesDate DESC";

                var dt = DAL.DatabaseHelper.GetDataTable(query, CommandType.Text);

                dgvInvoices.Rows.Clear();
                foreach (DataRow row in dt.Rows)
                {
                    dgvInvoices.Rows.Add(
                        row["InvNo"],
                        Convert.ToDateTime(row["SalesDate"]).ToString("yyyy-MM-dd"),
                        Convert.ToDecimal(row["Amount"]).ToString("N2"),
                        row["CustomerName"]
                    );
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading invoices: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnViewInvoice_Click(object sender, EventArgs e)
        {
            if (dgvInvoices.SelectedRows.Count == 0)
            {
                MessageBox.Show("Please select an invoice from the list to view.", "No Selection",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string invNo = dgvInvoices.SelectedRows[0].Cells[0].Value.ToString();

            using (ReportViewer reportViewer = new ReportViewer())
            {
                bool loadSuccess = reportViewer.LoadReport(invNo);

                if (loadSuccess)
                {
                    reportViewer.ShowDialog(this);
                }
            }
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (dgvInvoices.SelectedRows.Count == 0)
            {
                MessageBox.Show("Please select an invoice to edit.", "No Selection",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string invNo = dgvInvoices.SelectedRows[0].Cells["colInvNo"].Value.ToString();

            using (EditInvoice editForm = new EditInvoice(invNo))
            {
                if (editForm.ShowDialog(this) == DialogResult.OK)
                {
                    LoadInvoices();
                }
            }
        }
    }
}
