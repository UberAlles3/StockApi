using SqlLayer;
using SqlLayer.SQL_Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
//using PC = StockApi.ExcelManager.PositionColumns;
//using TC = StockApi.ExcelManager.TradeColumns;
using YahooLayer;

namespace StockApi
{
    public class Performance
    {
        private List<PerformanceItem> _performanceList = new List<PerformanceItem>();
        StockSummary _stockSummary;

        public Performance(StockSummary stockSummary)
        {
            _stockSummary = stockSummary;
        }

        public void GetLatestBuyPerformance(MarketData dowMarket, List<ExcelPosition> positionList, List<ExcelTrade> tradeList)
        {
            bool buyAndSold;

            // Get latest DOW level from trades, replace that latest trade's DOW level with this.
            int dowLast;
            if (dowMarket.CurrentLevel.NumericValue > 0)
                dowLast = Convert.ToInt32(dowMarket.CurrentLevel.NumericValue);
            else
            {
                //string dow = tradesDataTable.AsEnumerable().Where(x => x[(int)TC.DowLevel].ToString().Trim() != "0" && x[(int)TC.DowLevel].ToString().Trim() != "").Last().ItemArray[(int)TC.DowLevel].ToString();
                string dow = tradeList.Last().DOW.ToString();

                dowLast = 0;
                if (dow._IsDecimal())
                {
                    dowLast = Convert.ToInt32(dow);
                }
            }

            // Get last 25 buys
            List<ExcelTrade> buyTrades = tradeList.Where(x => x.BuySell == "Buy" || x.BuySell == "Buy Shrt").OrderByDescending(x => x.TradeDate).Take(25).ToList();
            buyTrades = buyTrades.OrderByDescending(x => x.TradeDate).Take(25).OrderBy(x => x.TradeDate).ToList();

            _performanceList.Clear();
            foreach (ExcelTrade trade in buyTrades)
            {
                // Search in positions for ticker to get current price 
                string ticker = trade.Symbol;

                // Search in positions for ticker to get current price 
                if (positionList.Where(x => x.Symbol == ticker).Count() == 0)
                {
                    continue; // Sold a stock that has been liquidated and has no current price in the positions table
                }

                ExcelPosition position = positionList.Where(x => x.Symbol == ticker).First();

                double currentPrice = 0;
                currentPrice = position.Price;

                double percentage = 1;
                percentage = (1 - (position.BuyPrice / position.Price));

                // See if there was a later sell off and eliminate it
                buyAndSold = false;
                if (position.BuySell == "Sell")
                {
                    buyAndSold = true;
                }

                // profit/ loss   
                double profit = currentPrice - position.BuyPrice;

                // Get the DOW level
                string temp = trade.DOW.ToString();
                int dowLevel = 0;
                if (temp._IsDecimal())
                {
                    dowLevel = Convert.ToInt32(temp);
                }

                PerformanceItem pi = new PerformanceItem()
                {
                    TradeDate = trade.TradeDate,
                    Ticker = ticker,
                    Quantity = (int)position.BuyQuantity,
                    TradePrice = position.BuyPrice,
                    CurrentPrice = currentPrice,
                    Percentage = percentage,
                    Profit = profit,
                    TotalProfit = position.BuyQuantity * profit,
                    DowLevel = dowLevel,
                    SoldAndBought = buyAndSold
                };

                _performanceList.Add(pi);
            }
            _performanceList.Last().DowLevel = dowLast;
        }
        public void ShowPerformanceForm(Form1 form1)
        {
            PerformanceForm pf = new PerformanceForm(_performanceList);
            pf.Owner = form1;
            pf.Show();
        }

        public List<PerformanceItem> GetLatestSellPerformance(List<ExcelPosition> positionList, List<ExcelTrade> tradeList)
        {
            StockHistory stockHistory = new StockHistory();
            List<PerformanceItem> performanceList = new List<PerformanceItem>();
            bool soldAndBought = false;

            // Get last 25 sells
            List<ExcelTrade> sellTrades = tradeList.Where(x => x.BuySell == "Sell" || x.BuySell == "Sell Shrt").OrderByDescending(x => x.TradeDate).Take(25).ToList();
            sellTrades = sellTrades.OrderByDescending(x => x.TradeDate).Take(25).OrderBy(x => x.TradeDate).ToList();

            //IEnumerable<DataRow> sellTrades = tradesDataTable.AsEnumerable().Where(x => x[(int)TC.BuySell].ToString() == "Sell" && x[(int)TC.TradeDate].ToString().Trim() != "" && x[(int)TC.QuantityHeld].ToString().Trim() != "0");
            //sellTrades = sellTrades.OrderByDescending(x => x[(int)TC.TradeDate]).Take(25).OrderBy(x => x[(int)TC.TradeDate]);

            performanceList.Clear();
            foreach (ExcelTrade trade in sellTrades)
            {
                string ticker = trade.Symbol;

                // Search in positions for ticker to get current price 
                if (positionList.Where(x => x.Symbol == ticker).Count() == 0)
                {
                    continue; // Sold a stock that has been liquidated and has no current price in the positions table
                }

                ExcelPosition position = positionList.Where(x => x.Symbol == ticker).First();

                double currentPrice = 0;
                currentPrice = position.Price;

                double percentage = 1;
                percentage = (1 - (position.Price / position.SellPrice));

                // See if there was a later buyback and eliminate it
                soldAndBought = false;
                if (position.BuySell == "Buy")
                {
                    soldAndBought = true;
                }

                // profit/ loss   
                double profit = position.SellPrice - currentPrice;

                PerformanceItem pi = new PerformanceItem()
                {
                    TradeDate = trade.TradeDate,
                    Ticker = ticker,
                    Quantity = (int)position.SellQuantity,
                    TradePrice = position.SellPrice,
                    CurrentPrice = currentPrice,
                    Percentage = percentage,
                    Profit = profit,
                    TotalProfit = position.SellQuantity * profit,
                    DowLevel = 0,
                    SoldAndBought = soldAndBought
                };

                performanceList.Add(pi);
            }

            return performanceList;
        }

        public async Task<List<PerformanceItem>> GetLiquidationPerformance(List<ExcelPosition> positionList, List<ExcelTrade> tradeList)
        {
            StockHistory stockHistory = new StockHistory();
            List<PerformanceItem> performanceList = new List<PerformanceItem>();
            SqlCrudOperations sqlCrudOperations = new SqlCrudOperations();
            SqlMetric metric;

            // Get liquidations for this last year
            //List<ExcelTrade> tickerTrades = tradeList.Where(x => x.BuySell == "Sell" && x.QuantityHeld == 0).OrderByDescending(x => x.TradeDate).Skip(3).ToList();
            List<ExcelTrade> tickerTrades = tradeList.Where(x => x.BuySell == "Sell" && x.QuantityHeld == 0 && x.TradeDate > DateTime.Now.AddMonths(-18)).OrderByDescending(x => x.TradeDate).Skip(0).ToList();
            tickerTrades = tickerTrades.OrderBy(x => x.TradeDate).ToList();

            //IEnumerable<DataRow> tickerTrades = tradesDataTable.AsEnumerable().Where(x => x[(int)TC.BuySell].ToString() == "Sell" && x[(int)TC.TradeDate].ToString().Trim() != "" && Convert.ToDateTime(x[(int)TC.TradeDate]) > DateTime.Now.AddYears(-1) && x[(int)TC.QuantityHeld].ToString().Trim() == "0").Skip(5);
            //tickerTrades = tickerTrades.OrderBy(x => x[(int)TC.TradeDate]).Take(25);

            performanceList.Clear();
            foreach (ExcelTrade trade in tickerTrades)
            {
                // Get current price 
                string ticker = trade.Symbol;
                int quantity = (int)trade.Quantity;

                var count = positionList.Where(x => x.Symbol == ticker).Count();

                if (count > 0)
                    continue;

                // Don't report on bad metric stocks
                metric = sqlCrudOperations.GetMetricList(DateTime.Now.AddYears(-1), ticker).OrderBy(x => x.Year).ThenBy(x => x.Month).LastOrDefault();
                
                if (metric != null && metric.FinalMetric < .99)
                    continue;

                // Get current price for sold stock, some stock can get delisted
                decimal currentPrice = 0;
                try
                {
                    currentPrice = await stockHistory.GetTodaysPrice(ticker);
                }
                catch (Exception ex)
                {
                    if (ex.Message.Contains("Not Found"))
                        continue;
                    else
                        throw ex;
                }

                if (currentPrice == 0)
                {
                    currentPrice = 999;
                }

                // Get the price sold
                double soldPrice = trade.Price;

                // profit/ loss   
                double profit = soldPrice - (double)currentPrice;

                double percentage = 1;
                percentage = 1 - ((double)currentPrice / soldPrice);

                PerformanceItem pi = new PerformanceItem()
                {
                    TradeDate = trade.TradeDate,
                    Ticker = ticker,
                    Quantity = quantity,
                    TradePrice = soldPrice,
                    CurrentPrice = (double)currentPrice,
                    Percentage = percentage,
                    Profit = profit,
                    TotalProfit = quantity * profit,
                    DowLevel = 0
                };

                performanceList.Add(pi);
            }

            return performanceList;
        }

        public void ShowLiquidationPerformanceForm(Form1 form1, List<PerformanceItem> performanceList, string title, int formType)
        {
            PerformanceFormLiquidations pf = new PerformanceFormLiquidations(performanceList);
            pf.Text = title;
            pf.Owner = form1;
            pf.formType = formType;
            pf.Show();
        }
    }

    public class PerformanceItem
    {
        public DateTime TradeDate { get; set; }
        public string Ticker { get; set; }
        public int Quantity { get; set; }
        public double TradePrice { get; set; }
        public double CurrentPrice { get; set; }
        public double Percentage { get; set; }
        public double Profit { get; set; }
        public double TotalProfit { get; set; }
        public int DowLevel { get; set; }
        public bool SoldAndBought { get; set; }
    }
}
