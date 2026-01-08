using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sales_System.Models
{
    public class Product
    {
        public string ProductName { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Total { get; set; }
    }

    public class InvoiceReport
    {
        public string InvNo { get; set; }
        public DateTime SalesDate { get; set; }
        public string CustomerName { get; set; }
        public string Address { get; set; }
        public string Tel { get; set; }
        public string SalesType { get; set; }
        public decimal TotalAmount { get; set; }
        public List<InvoiceDetail> Details { get; set; }
    }

    public class InvoiceDetail
    {
        public int SalesLineID { get; set; }
        public string ProductName { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal { get; set; }
    }
}
