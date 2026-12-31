using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Palmmedia.ReportGenerator.Core.CodeAnalysis;
using Palmmedia.ReportGenerator.Core.Parser;
using Palmmedia.ReportGenerator.Core.Reporting;
using Xunit;

namespace Palmmedia.ReportGenerator.Core.Test.Reporting.Builders
{
    [Collection("FileManager")]
    public class LCovSummaryReportBuilderTest : IDisposable
    {
        private readonly string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());

        public LCovSummaryReportBuilderTest()
        {
            Directory.CreateDirectory(this.directory);
        }

        public void Dispose()
        {
            Directory.Delete(this.directory, true);
        }

        /// <summary>
        /// Istanbul has no DA element for the line of a function declaration.
        /// </summary>
        [Fact]
        public void CreateSummaryReport_DeclarationNotCoverable_FirstVisitedLineUsed()
        {
            string[] lines = this.ConvertToLCov(
                "coverage.info",
                "SF:view.js",
                "FN:1,View",
                "FN:5,unused",
                "FNDA:93,View",
                "FNDA:0,unused",
                "DA:2,93",
                "DA:3,40",
                "DA:6,0",
                "end_of_record");

            Assert.Equal(new[] { "FNDA:93,View", "FNDA:0,unused" }, lines.Where(l => l.StartsWith("FNDA:")));
            Assert.Contains("FNH:1", lines);
        }

        /// <summary>
        /// The line of 'exports.lookup = function lookup() {' is visited when the file is loaded.
        /// </summary>
        [Fact]
        public void CreateSummaryReport_DeclarationVisitedButFunctionNotExecuted_NoVisits()
        {
            string[] lines = this.ConvertToLCov(
                "coverage.info",
                "SF:view.js",
                "FN:1,lookup",
                "FN:4,render",
                "FNDA:0,lookup",
                "FNDA:82,render",
                "DA:1,1",
                "DA:2,0",
                "DA:4,1",
                "DA:5,82",
                "end_of_record");

            Assert.Equal(new[] { "FNDA:0,lookup", "FNDA:1,render" }, lines.Where(l => l.StartsWith("FNDA:")));
            Assert.Contains("FNH:1", lines);
        }

        [Fact]
        public void CreateSummaryReport_Clover_VisitsMatchCoveredMethods()
        {
            string[] lines = this.ConvertToLCov(
                "clover.xml",
                File.ReadAllLines(Path.Combine(FileManager.GetJavaReportDirectory(), "Clover_OpenClover4.3.1.xml")));

            int visitedMethods = lines.Count(l => l.StartsWith("FNDA:") && !l.StartsWith("FNDA:0,"));
            int coveredMethods = lines.Where(l => l.StartsWith("FNH:")).Sum(l => int.Parse(l.Substring(4)));

            Assert.Equal(6, coveredMethods);
            Assert.Equal(coveredMethods, visitedMethods);
        }

        private string[] ConvertToLCov(string fileName, params string[] report)
        {
            string reportPath = Path.Combine(this.directory, fileName);
            File.WriteAllLines(reportPath, report);

            // The overloads taking a parser result do not validate the configuration, which creates the target directory
            Directory.CreateDirectory(Path.Combine(this.directory, "report"));

            var reportConfiguration = new ReportConfigurationBuilder().Create(new Dictionary<string, string>()
            {
                { "reports", reportPath },
                { "targetdir", Path.Combine(this.directory, "report") },
                { "reporttypes", "lcov" }
            });
            var settings = new Settings();

            var parserResult = new CoverageReportParser(new ReportContext(reportConfiguration, settings))
                .ParseFiles(reportConfiguration.ReportFiles);

            new Generator().GenerateReport(
                reportConfiguration,
                settings,
                new MinimumCoverageThresholds(),
                new RiskHotspotsAnalysisThresholds(),
                parserResult);

            return File.ReadAllLines(Path.Combine(reportConfiguration.TargetDirectory, "lcov.info"));
        }
    }
}