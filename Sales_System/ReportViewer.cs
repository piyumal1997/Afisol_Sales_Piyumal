using System;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Windows.Forms;
using CrystalDecisions.CrystalReports.Engine;
using Sales_System.DAL;

namespace Sales_System
{
    public partial class ReportViewer : Form
    {
        private ReportDocument reportDocument;

        public ReportViewer()
        {
            InitializeComponent();
            this.FormClosed += ReportViewer_FormClosed;
        }

        private void ReportViewer_FormClosed(object sender, FormClosedEventArgs e)
        {
            reportDocument?.Dispose();
        }

        public bool LoadReport(string invoiceNo)
        {
            try
            {
                SqlParameter[] parameters = new SqlParameter[]
                {
                    new SqlParameter("@InvoiceNo", SqlDbType.VarChar) { Value = invoiceNo }
                };

                DataSet ds = DatabaseHelper.GetDataSet("sp_GetInvoiceReport", CommandType.StoredProcedure, parameters);

                if (ds == null || ds.Tables.Count < 2 || ds.Tables[0].Rows.Count == 0)
                {
                    MessageBox.Show("No data found for the selected invoice.", "No Data",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return false;
                }

                
                ds.Tables[0].TableName = "InvoiceHeader";
                ds.Tables[1].TableName = "InvoiceDetails";
                Console.WriteLine(ds.Tables[0]);

                if (!ds.Tables[1].Columns.Contains("InvNo"))
                {
                    ds.Tables[1].Columns.Add("InvNo", typeof(string));
                }

                string headerInvNo = ds.Tables[0].Rows[0]["InvNo"].ToString();
                foreach (DataRow detailRow in ds.Tables[1].Rows)
                {
                    detailRow["InvNo"] = headerInvNo;
                    Console.WriteLine(detailRow["InvNo"]);
                }

                string reportPath = Path.Combine(Application.StartupPath, "InvoiceReport.rpt");

                if (!File.Exists(reportPath))
                {
                    MessageBox.Show($"Report file not found:\n{reportPath}\n\nEnsure InvoiceReport.rpt exists and is copied to output.",
                        "File Not Found", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }

                reportDocument = new ReportDocument();
                reportDocument.Load(reportPath);

                reportDocument.SetDataSource(ds);

                crystalReportViewer1.ReportSource = reportDocument;
                crystalReportViewer1.RefreshReport();

                return true;
            }
            catch (Exception ex)
            {
                string fullError = ex.Message;
                if (ex.InnerException != null)
                    fullError += "\n\nInner Exception: " + ex.InnerException.Message;

                MessageBox.Show($"Error loading report:\n{fullError}", "Report Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                reportDocument?.Dispose();
                return false;
            }
        }
    }
}