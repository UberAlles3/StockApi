using SqlLayer;
using SqlLayer.SQL_Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Web;

// Code insync winform/web
namespace YahooLayer
{
    public class StockSummary : YahooFinanceBase 
    {
        public enum ValuationEnum
        {
            UnderValued,
            FairValue,
            OverValued
        }

        private static readonly string _summaryUrl = "https://finance.yahoo.com/quote/???";
        private static readonly string _summaryMarketBeatUrl = "https://www.marketbeat.com/stocks/NYSE/???/";

        public Color DividendColor      = YahooFinanceBase.ForeColor;
        public Color EPSColor           = YahooFinanceBase.ForeColor;
        public Color ProfitMarginColor  = YahooFinanceBase.ForeColor;
        public Color OneYearTargetColor = YahooFinanceBase.ForeColor;
        public Color EarningsDateColor  = YahooFinanceBase.ForeColor;

        public string _html = "";
        public string _marketBeatHtml = "";
        private string companyName = "";
        public string CompanyOverview = "";
        public string Sector = "";
        public int AverageSectorPE = 20;
        public ValuationEnum Valuation = ValuationEnum.FairValue;
        public Dictionary<string, int> _sectors = new Dictionary<string, int>() { { "Technology", 35 }, { "Energy", 15 }, { "Materials", 25 }, { "Industrials", 26 }, { "Utilities", 21 }, { "Healthcare", 20 }, { "Real Estate", 36 }, { "Financial Services", 16 }, { "Communication Services", 21 }, { "Consumer Defensive", 24 } };
        public Exception LastException = null;
        public string Error = "";

        public string CompanyName { get => companyName; set => companyName = value; }

        public StringSafeType<Decimal> DividendString = new StringSafeType<decimal>("--");
        public StringSafeType<Decimal> EarningsPerShareString = new StringSafeType<decimal>("--");
        public StringSafeType<Decimal> ProfitMarginString = new StringSafeType<decimal>("--");
        public StringSafeType<Decimal> OneYearTargetPriceString = new StringSafeType<decimal>("--");
        public StringSafeType<Decimal> PriceString = new StringSafeType<decimal>("--");
        public StringSafeType<Decimal> VolatilityString = new StringSafeType<decimal>("--");
        public StringSafeType<Decimal> YearsRangeLow = new StringSafeType<decimal>("--");
        public StringSafeType<Decimal> YearsRangeHigh = new StringSafeType<decimal>("--");
        public StringSafeType<DateTime> EarningsDateString = new StringSafeType<DateTime>("--");

        public SqlTicker sqlTicker = new SqlTicker();

        public StockSummary()
        {
            DividendColor      = _normalColor;
            EPSColor           = _normalColor;
            ProfitMarginColor  = _normalColor;
            OneYearTargetColor = _normalColor;
            EarningsDateColor  = _normalColor;
        }

        ////////////////////////////////////////////
        ///                Methods
        ////////////////////////////////////////////
        public override async Task<bool> GetStockData(string ticker)
        {
            Error = "";
            LastException = null;
            string searchTerm = "";

            Ticker = ticker;

            _html = await GetHtmlForTicker(_summaryUrl, Ticker);

            CompanyName = GetDataByTagName(_html, "title", Ticker);
            CompanyName = CompanyName.Substring(0, CompanyName.IndexOf(")") + 1);
            CompanyName = HttpUtility.HtmlDecode(CompanyName);

            if (CompanyName == "")
            {
                CompanyName = "Not Found";
                return false;
            }

            try
            {
                Debug.WriteLine("GetStockSummary()");

                // Price
                string tempPrice;
                searchTerm = SearchTerms.Find(x => x.Name == "Price").Term;
                if(searchTerm != "")
                {
                    //string tempPrice = GetValueFromHtmlBySearchTerm(_html, searchTerm, YahooFinanceBase.NotApplicable, 3);
                    //PriceString.StringValue = (" " + tempPrice + " ")._BetweenFirstLast(" ", "x").Trim();
                }
                else
                {
                    // Bid
                    searchTerm = SearchTerms.Find(x => x.Name == "BidPrice").Term;
                    tempPrice = GetValueFromHtmlBySearchTerm(_html, searchTerm, YahooFinanceBase.NotApplicable, 3);
                    tempPrice = (" " + tempPrice + " ")._BetweenFirstLast(" ", "x").Trim();
                    if(tempPrice != "")
                    {
                        decimal bidPrice = Convert.ToDecimal(tempPrice);
                        //Ask
                        searchTerm = SearchTerms.Find(x => x.Name == "AskPrice").Term;
                        tempPrice = GetValueFromHtmlBySearchTerm(_html, searchTerm, YahooFinanceBase.NotApplicable, 3);
                        tempPrice = (" " + tempPrice + " ")._BetweenFirstLast(" ", "x").Trim();
                        decimal askPrice = Convert.ToDecimal(tempPrice);

                        PriceString.NumericValue = (askPrice + bidPrice) / 2;
                    }
                    else
                    {
                        StockHistory stockHistory = new StockHistory();
                        PriceString.NumericValue = await stockHistory.GetTodaysPrice(ticker);
                    }

                }
                // EPS
                searchTerm = SearchTerms.Find(x => x.Name == "EPS").Term;
                EarningsPerShareString.StringValue = GetValueFromHtmlBySearchTerm(_html, searchTerm, "--", 4);

                // Volatility
                searchTerm = SearchTerms.Find(x => x.Name == "Volatility").Term;
                VolatilityString.StringValue = GetValueFromHtmlBySearchTerm(_html, searchTerm, "1", 3);
                if (VolatilityString.NumericValue == 0)
                    VolatilityString.NumericValue = 1;

                // Dividend
                searchTerm = SearchTerms.Find(x => x.Name == "Dividend").Term;
                string dividend = GetValueFromHtmlBySearchTerm(_html, searchTerm, "0", 3);
                if (!dividend.Contains(YahooFinanceBase.NotApplicable) && dividend.IndexOf("(") > 1)
                {
                    dividend = dividend.Substring(dividend.IndexOf("(") + 1);
                    dividend = dividend.Substring(0, dividend.IndexOf(")") - 1);
                }
                else
                {
                    searchTerm = SearchTerms.Find(x => x.Name == "Dividend2").Term;
                    dividend = GetValueFromHtmlBySearchTerm(_html, searchTerm, "0", 3);
                }
                DividendString.StringValue = dividend;

                // One year target
                searchTerm = SearchTerms.Find(x => x.Name == "One Year Target").Term;
                OneYearTargetPriceString.StringValue = GetValueFromHtmlBySearchTerm(_html, searchTerm, YahooFinanceBase.NotApplicable, 4).Trim();
                if (OneYearTargetPriceString.NumericValue == 0)
                {
                    // Get MarketBeat data
                    try
                    {
                        _marketBeatHtml = await GetHtmlForTicker(_summaryMarketBeatUrl, Ticker);
                        searchTerm = "Average Price Target for";
                        OneYearTargetPriceString.StringValue = GetValueFromHtmlBySearchTerm(_marketBeatHtml, searchTerm, YahooFinanceBase.NotApplicable, 4).Trim().Replace("$", "");
                        if (OneYearTargetPriceString.StringValue == "--")
                        {
                            OneYearTargetPriceString.StringValue = PriceString.StringValue;
                        }
                    }
                    catch
                    {
                        OneYearTargetPriceString.StringValue = PriceString.StringValue;
                    }
                }

                //Profit Margin %
                searchTerm = SearchTerms.Find(x => x.Name == "Profit Margin").Term;
                string profitMarginString = GetValueFromHtmlBySearchTerm(_html, searchTerm, YahooFinanceBase.NotApplicable, 2);
                if (profitMarginString != YahooFinanceBase.NotApplicable && profitMarginString.IndexOf("%") > 0)
                    ProfitMarginString.StringValue = profitMarginString.Substring(0, profitMarginString.IndexOf("%"));
                else
                    ProfitMarginString.StringValue = YahooFinanceBase.NotApplicable;

                // 52 Week Range
                searchTerm = SearchTerms.Find(x => x.Name == "52 Week Range").Term;
                string range = GetValueFromHtmlBySearchTerm(_html, searchTerm, YahooFinanceBase.NotApplicable, 4);
                int idx = range.IndexOf("-");
                if (idx > 0)
                {
                    YearsRangeLow.StringValue = range.Substring(0, idx).Trim();
                    YearsRangeHigh.StringValue = range.Substring(idx + 1).Trim();
                }
                else // Mutual funds don't have 52 week range value on yahoo!
                {

                    YearsRangeLow.StringValue = PriceString.StringValue;  // Fake it
                    YearsRangeHigh.StringValue = PriceString.StringValue;
                }

                // Earnings Date
                searchTerm = SearchTerms.Find(x => x.Name == "Earnings Date").Term;
                EarningsDateString.StringValue = GetValueFromHtmlBySearchTerm(_html, searchTerm, YahooFinanceBase.NotApplicable, 3);

                Debug.WriteLine("GetStockSummary() Company Overview");
                // Company Overview
                searchTerm = SearchTerms.Find(x => x.Name == "Company Overview").Term;
                string htmlSnippet = GetPartialHtmlFromHtmlBySearchTerm(_html, searchTerm, 6000);
                htmlSnippet = HttpUtility.HtmlDecode(htmlSnippet);
                string[] parts = htmlSnippet.Split('>');

                try
                {
                    AverageSectorPE = 20;

                    int secFound = parts.Where(x => x.Contains("Sector<")).Count();

                    if (secFound > 0)
                    {
                        int sectorIndex = parts.Select((s, i) => new { i, s }).Where(x => x.s.Contains("Sector<")).Select(t => t.i).First();
                        sectorIndex -= 3;

                        string[] words = (parts[sectorIndex] + " |").Split(' ');
                        if (words.Length > 2)
                            this.Sector = words[0] + " " + words[1];
                        else
                            this.Sector = (parts[sectorIndex] + " |").Split(' ')[0];
                        // find average PE for Sector
                        if (_sectors.ContainsKey(Sector))
                            AverageSectorPE = _sectors.First(x => x.Key == Sector).Value;
                    }
                }
                catch (Exception ex)
                {
                    Error = $"******ERROR **********\r\nGetStockData()\r\n  {ticker} {searchTerm}\r\n  { ex.StackTrace}\r\n";
                    logger.Error(Error);
                    LastException = ex;
                    Debug.WriteLine(Error);
                    throw ex;
                }

                parts = parts.Where(x => x.Length > 5).ToArray<string>();
                parts = parts.Where(x => x.Substring(0, 1) != "<").ToArray<string>();
                parts = parts.Where(x => x.Substring(0, 2) != " <").ToArray<string>();
                parts = parts.Where(x => x.Substring(0, 3) != "  <").ToArray<string>();
                parts = parts.Where(x => x.Substring(0, 4) != "   <").ToArray<string>();
                string longest = "No company description";
                if (parts.Length > 0)
                    longest = parts.OrderByDescending(s => s.Length).First();

                CompanyOverview = longest._TrimSuffix("</");

                ///////////////////////////////////
                ///      Save to SQL Server
                SqlCrudOperations _finacialStatement = new SqlCrudOperations();
                _finacialStatement.SaveSummary(MapFrom(this));
            }
            catch (Exception ex)
            {
                Error = $"******ERROR **********\r\nGetStockData()\r\n  {ticker} {searchTerm}\r\n  { ex.StackTrace}\r\n";
                logger.Error(Error);
                LastException = ex;
                Debug.WriteLine(Error);
                throw ex;
            }

            //*******************
            //    Set Colors
            //*******************
            DividendColor = _normalColor;
            if (DividendString.NumericValue > 1.5M)
                DividendColor = _goodColor;
            EPSColor = _normalColor;
            if (EarningsPerShareString.NumericValue < -1)
                EPSColor = _badColor;
            else if (EarningsPerShareString.NumericValue > 1)
                EPSColor = _goodColor;
            if (ProfitMarginString.NumericValue < -2)
                ProfitMarginColor = _badColor;
            else if (ProfitMarginString.NumericValue > 2)
                ProfitMarginColor = _goodColor;
            else
                ProfitMarginColor = _normalColor;

            OneYearTargetColor = _normalColor;
            if (OneYearTargetPriceString.NumericValue < PriceString.NumericValue * .9M)
                OneYearTargetColor = _badColor;
            else if (OneYearTargetPriceString.NumericValue > PriceString.NumericValue * 1.1M)
                OneYearTargetColor = _goodColor;

            EarningsDateColor = _normalColor;
            if (EarningsDateString.IsDateTime)
            {
                DateTime dt = (EarningsDateString.DateTimeValue ?? DateTime.Now).Date;
                if (dt == DateTime.Now.Date)
                    EarningsDateColor = _goodColor;
                else if (dt == DateTime.Now.AddDays(1).Date)
                    EarningsDateColor = Color.LightGreen;
            }

            return true;
        }

        public void SetCalculatedPE(StockDownloads stockDownloads)
        {
            // Combine profit growth and margin into a number
            decimal marginFactor = 1 + (stockDownloads.stockSummary.ProfitMarginString.NumericValue / 100M);
            stockDownloads.stockStatistics.CalculatedPEString.StringValue = (stockDownloads.stockStatistics.ForwardPEString.NumericValue / (marginFactor * stockDownloads.stockIncomeStatement.ProfitGrowth)).ToString("0.00");
            stockDownloads.stockSummary.Valuation = StockSummary.ValuationEnum.FairValue;

            //if (_stockSummary.CalculatedPEString.NumericValue > 0 && _stockSummary.CalculatedPEString.NumericValue > (decimal)_stockSummary.AverageSectorPE * 1.3M) // Over valued
            if (stockDownloads.stockStatistics.CalculatedPEString.NumericValue > 0 && stockDownloads.stockStatistics.CalculatedPEString.NumericValue > (decimal)stockDownloads.stockSummary.AverageSectorPE * 1.35M) // Over valued
                stockDownloads.stockSummary.Valuation = StockSummary.ValuationEnum.OverValued;
            else if (stockDownloads.stockStatistics.CalculatedPEString.NumericValue > 0 && stockDownloads.stockStatistics.CalculatedPEString.NumericValue < (decimal)stockDownloads.stockSummary.AverageSectorPE * .70M) // Under valued
                stockDownloads.stockSummary.Valuation = StockSummary.ValuationEnum.UnderValued;
        }

        /// /////////////////////////////////////////////////////////////////////////////////////////
        ///                                    SQL Support
        /// /////////////////////////////////////////////////////////////////////////////////////////
        public bool CheckSqlForRecentData()
        {
            SqlCrudOperations sqlFinancialStatement = new SqlCrudOperations();
            List<SqlSummary> entities = sqlFinancialStatement.GetSummaryList(Ticker);
            Random random = new Random();

            if (entities.Count > 0)
            {
                DateTime staleDate = DateTime.Now.Date.AddDays(-12 + random.Next(1, 4));

                if (entities[0].UpdateDate > staleDate) // We have recent data in the database, use it.
                {
                    MapFill(entities[0]);
                    return true;
                }

                return false; // need to go out and download new data
            }

            return false;
        }

        public static SqlSummary MapFrom(StockSummary source)
        {
            SqlSummary sqlSummary = new SqlSummary();

            sqlSummary.Ticker = source.Ticker;
            sqlSummary.Valuation = (SqlLayer.SQL_Models.ValuationEnum)(int)source.Valuation;
            sqlSummary.Dividend = (double)source.DividendString.NumericValue;
            sqlSummary.EarningsPerShare = (double)source.EarningsPerShareString.NumericValue;
            sqlSummary.ProfitMargin = (double)source.ProfitMarginString.NumericValue;
            sqlSummary.OneYearTargetPrice = (double)source.OneYearTargetPriceString.NumericValue;
            sqlSummary.Price = (double)source.PriceString.NumericValue;
            sqlSummary.Volatility = (double)source.VolatilityString.NumericValue;
            sqlSummary.YearsRangeLow = (double)source.YearsRangeLow.NumericValue;
            sqlSummary.YearsRangeHigh = (double)source.YearsRangeHigh.NumericValue;
            sqlSummary.EarningsDate = source.EarningsDateString.DateTimeValue;
            sqlSummary.UpdateDate = DateTime.Now.Date;

            return sqlSummary;
        }

        public void MapFill(SqlSummary source)
        {
            Ticker = source.Ticker;
            Valuation = (ValuationEnum)(int)source.Valuation;
            DividendString.NumericValue = (decimal)source.Dividend;
            EarningsPerShareString.NumericValue = (decimal)source.EarningsPerShare;
            ProfitMarginString.NumericValue = (decimal)source.ProfitMargin;
            OneYearTargetPriceString.NumericValue = (decimal)source.OneYearTargetPrice;
            PriceString.NumericValue = (decimal)source.Price;
            VolatilityString.NumericValue = (decimal)source.Volatility;
            YearsRangeLow.NumericValue = (decimal)source.YearsRangeLow;
            YearsRangeHigh.NumericValue = (decimal)source.YearsRangeHigh;
            EarningsDateString.DateTimeValue = source.EarningsDate;

            return;
        }
    }
}