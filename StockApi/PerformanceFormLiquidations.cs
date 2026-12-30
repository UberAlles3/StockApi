using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace StockApi
{
    public partial class PerformanceFormLiquidations : Form
    {
        private enum GridColumns
        {
            TradeDate,
            Ticker,
            Quantity,
            TradePrice,
            CurrentPrice,
            Percentage,
            Profit,
            TotalProfit,
            DowLevel,
            SoldAndBought
        }

        List<PerformanceItem> _performanceList = null;
        public int formType = 0;

        public PerformanceFormLiquidations(List<PerformanceItem> performanceList)
        {
            InitializeComponent();
            _performanceList = performanceList;
        }

        private void PerformanceForm_Load(object sender, EventArgs e)
        {
            if (formType == 0)
                lblColorExplanation.Visible = true;
            else
                lblColorExplanation.Visible = false;

            var bindingList = new BindingList<PerformanceItem>(_performanceList);
            dataGridView2.DataSource = new BindingSource(bindingList, null);

            this.BackColor = dataGridView2.BackgroundColor;
            dataGridView2.DefaultCellStyle.ForeColor = Form1.TextForeColor;
            dataGridView2.DefaultCellStyle.SelectionForeColor = Form1.TextForeColor;
            dataGridView2.DefaultCellStyle.BackColor = Color.Black;
            dataGridView2.DefaultCellStyle.SelectionBackColor = Color.Black;

            dataGridView2.Columns[(int)GridColumns.TradeDate].Width = 80;
            ////dataGridView2.Columns[0].DefaultCellStyle.Format = "MM/dd/yyyy";
            dataGridView2.Columns[(int)GridColumns.Ticker].Width = 50;
            // Quantity
            dataGridView2.Columns[(int)GridColumns.Quantity].Width = 60;
            dataGridView2.Columns[(int)GridColumns.Quantity].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dataGridView2.Columns[(int)GridColumns.Quantity].DefaultCellStyle.Format = "#####";
            // Sold Price
            dataGridView2.Columns[(int)GridColumns.TradePrice].Width = 75;
            dataGridView2.Columns[(int)GridColumns.TradePrice].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dataGridView2.Columns[(int)GridColumns.TradePrice].DefaultCellStyle.Format = "N2";
            // Current Price
            dataGridView2.Columns[(int)GridColumns.CurrentPrice].Width = 75;
            dataGridView2.Columns[(int)GridColumns.CurrentPrice].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dataGridView2.Columns[(int)GridColumns.CurrentPrice].DefaultCellStyle.Format = "N2";
            // Percentage
            dataGridView2.Columns[(int)GridColumns.Percentage].Width = 75;
            dataGridView2.Columns[(int)GridColumns.Percentage].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dataGridView2.Columns[(int)GridColumns.Percentage].DefaultCellStyle.Format = "0%";
            // Profit
            dataGridView2.Columns[(int)GridColumns.Profit].Width = 75;
            dataGridView2.Columns[(int)GridColumns.Profit].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dataGridView2.Columns[(int)GridColumns.Profit].DefaultCellStyle.Format = "N2";
            // Total Profit
            dataGridView2.Columns[(int)GridColumns.TotalProfit].Width = 75;
            dataGridView2.Columns[(int)GridColumns.TotalProfit].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dataGridView2.Columns[(int)GridColumns.TotalProfit].DefaultCellStyle.Format = "N2";
            // DOW not used
            dataGridView2.Columns[(int)GridColumns.DowLevel].Width = 0;
            dataGridView2.Columns[(int)GridColumns.DowLevel].Visible = false;
            // Sold and Bought not used
            dataGridView2.Columns[(int)GridColumns.SoldAndBought].Width = 0;
            dataGridView2.Columns[(int)GridColumns.SoldAndBought].Visible = false;

            dataGridView2.Refresh();

            // Total Profit
            double totProfit = _performanceList.Sum(x => x.TotalProfit);
            lblTotalProfit.Text = totProfit.ToString("0.00");

            // Total Cost
            double totCost = _performanceList.Sum(x => (x.Quantity) * x.TradePrice);
            lblCost.Text = totCost.ToString("N2");
            // Current Worth
            double totWorth = _performanceList.Sum(x => (x.Quantity) * x.CurrentPrice);
            lblWorth.Text = totWorth.ToString("N2");
            // Buy Gain




            double sellingGain = ((totCost - totWorth) / totCost) * 100D;
            lblSellingGain.Text = sellingGain.ToString("N1") + "%";

            // Color big gainers and losers
            int i = 0;
            foreach (PerformanceItem pi in _performanceList)
            {
                if (pi.SoldAndBought)
                {
                    dataGridView2.Rows[i].Cells[(int)GridColumns.CurrentPrice].Style.ForeColor = Color.LightYellow;
                }
                if (pi.Percentage > .08)
                {
                    dataGridView2.Rows[i].Cells[(int)GridColumns.Percentage].Style.ForeColor = Color.LightGreen;
                }
                if (pi.Percentage < -.08)
                {
                    dataGridView2.Rows[i].Cells[(int)GridColumns.Percentage].Style.ForeColor = Color.LightPink;
                }
                if (pi.TotalProfit > Math.Abs(totProfit) / 12)
                {
                    dataGridView2.Rows[i].Cells[(int)GridColumns.Profit].Style.ForeColor = Color.LightGreen;
                    dataGridView2.Rows[i].Cells[(int)GridColumns.TotalProfit].Style.ForeColor = Color.LightGreen;
                }
                if (pi.TotalProfit < 0)
                {
                    dataGridView2.Rows[i].Cells[(int)GridColumns.Profit].Style.ForeColor = Color.LightPink;
                    dataGridView2.Rows[i].Cells[(int)GridColumns.TotalProfit].Style.ForeColor = Color.LightPink;
                }
                i++;
            }

            lblCost.Top = 42 + _performanceList.Count * 25;
            lblWorth.Top = lblTotalProfit.Top = lblCost.Top;
            this.Height = lblWorth.Top + 80;
        }
    }
}
