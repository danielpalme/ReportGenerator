using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using NSubstitute;
using Palmmedia.ReportGenerator.Core.Parser;
using Palmmedia.ReportGenerator.Core.Parser.Analysis;
using Palmmedia.ReportGenerator.Core.Parser.FileReading;
using Palmmedia.ReportGenerator.Core.Parser.Filtering;
using Palmmedia.ReportGenerator.Core.Parser.Preprocessing;
using Xunit;

namespace Palmmedia.ReportGenerator.Core.Test.Parser
{
    /// <summary>
    /// This is a test class for CloverParser and is intended
    /// to contain all CloverParser Unit Tests
    /// </summary>
    [Collection("FileManager")]
    public class CloverParserTest
    {
        private static readonly string FilePath1 = Path.Combine(FileManager.GetJavaReportDirectory(), "Clover_OpenClover4.3.1.xml");
        private static readonly string FilePath2 = Path.Combine(FileManager.GetOtherReportsDirectory(), "Clover_Istanbul_WithConditions.xml");

        private readonly ParserResult parserResult1, parserResult2;

        public CloverParserTest()
        {
            var filter = Substitute.For<IFilter>();
            filter.IsElementIncludedInReport(Arg.Any<string>()).Returns(true);

            var report = XDocument.Load(FilePath1);
            new CloverReportPreprocessor(new[] { "C:\\temp" }).Execute(report);
            this.parserResult1 = new CloverParser(filter, filter, filter).Parse(report);

            report = XDocument.Load(FilePath2);
            new CloverReportPreprocessor(new[] { "C:\\temp" }).Execute(report);
            this.parserResult2 = new CloverParser(filter, filter, filter).Parse(report);
        }

        /// <summary>
        /// A test for SupportsBranchCoverage
        /// </summary>
        [Fact]
        public void SupportsBranchCoverage()
        {
            Assert.True(this.parserResult1.SupportsBranchCoverage);
        }

        /// <summary>
        /// A test for NumberOfLineVisits
        /// </summary>
        [Fact]
        public void NumberOfLineVisitsTest()
        {
            var fileAnalysis = GetFileAnalysis(this.parserResult1.Assemblies, "TestClass", "C:\\temp\\test\\TestClass.java");
            Assert.Equal(1, fileAnalysis.Lines.Single(l => l.LineNumber == 15).LineVisits);
            Assert.Equal(1, fileAnalysis.Lines.Single(l => l.LineNumber == 17).LineVisits);
            Assert.Equal(0, fileAnalysis.Lines.Single(l => l.LineNumber == 20).LineVisits);
            Assert.Equal(-1, fileAnalysis.Lines.Single(l => l.LineNumber == 1).LineVisits);
        }

        /// <summary>
        /// A test for LineVisitStatus
        /// </summary>
        [Fact]
        public void LineVisitStatusTest()
        {
            var fileAnalysis = GetFileAnalysis(this.parserResult1.Assemblies, "TestClass", "C:\\temp\\test\\TestClass.java");

            var line = fileAnalysis.Lines.Single(l => l.LineNumber == 1);
            Assert.Equal(LineVisitStatus.NotCoverable, line.LineVisitStatus);

            line = fileAnalysis.Lines.Single(l => l.LineNumber == 12);
            Assert.Equal(LineVisitStatus.Covered, line.LineVisitStatus);

            line = fileAnalysis.Lines.Single(l => l.LineNumber == 15);
            Assert.Equal(LineVisitStatus.PartiallyCovered, line.LineVisitStatus);

            line = fileAnalysis.Lines.Single(l => l.LineNumber == 20);
            Assert.Equal(LineVisitStatus.NotCovered, line.LineVisitStatus);
        }

        /// <summary>
        /// A test for NumberOfFiles
        /// </summary>
        [Fact]
        public void NumberOfFilesTest()
        {
            Assert.Equal(7, this.parserResult1.Assemblies.SelectMany(a => a.Classes).SelectMany(a => a.Files).Distinct().Count());
        }

        /// <summary>
        /// A test for FilesOfClass
        /// </summary>
        [Fact]
        public void FilesOfClassTest()
        {
            Assert.Single(this.parserResult1.Assemblies.Single(a => a.Name == "test").Classes.Single(c => c.Name == "TestClass").Files);
            Assert.Single(this.parserResult1.Assemblies.Single(a => a.Name == "test").Classes.Single(c => c.Name == "GenericClass").Files);
        }

        /// <summary>
        /// A test for ClassesInAssembly
        /// </summary>
        [Fact]
        public void ClassesInAssemblyTest()
        {
            Assert.Equal(7, this.parserResult1.Assemblies.SelectMany(a => a.Classes).Count());
        }

        /// <summary>
        /// A test for Assemblies
        /// </summary>
        [Fact]
        public void AssembliesTest()
        {
            Assert.Equal(2, this.parserResult1.Assemblies.Count());
        }

        /// <summary>
        /// A test for GetCoverageQuotaOfClass.
        /// </summary>
        [Fact]
        public void GetCoverableLinesOfClassTest()
        {
            Assert.Equal(1, this.parserResult1.Assemblies.Single(a => a.Name == "test").Classes.Single(c => c.Name == "AbstractClass").CoverableLines);
        }

        /// <summary>
        /// A test for CodeElements
        /// </summary>
        [Fact]
        public void CodeElementsTest()
        {
            var codeElements = GetFile(this.parserResult1.Assemblies, "TestClass", "C:\\temp\\test\\TestClass.java").CodeElements;
            Assert.Equal(2, codeElements.Count());
        }

        /// <summary>
        /// Istanbul (Jest, Vitest, nyc) writes a line with branches only as 'cond' element with the visits in 'count'.
        /// 'truecount' and 'falsecount' contain the number of covered and uncovered branches.
        /// </summary>
        [Fact]
        public void IstanbulConditionTest()
        {
            var file = this.parserResult2.Assemblies.Single()
                .Classes.Single()
                .Files.Single();

            Assert.Equal(new[] { -1, 1, 5, 4, 0, 0 }, file.LineCoverage);
            Assert.Equal(5, file.CoverableLines);
            Assert.Equal(3, file.CoveredLines);

            Assert.Equal(LineVisitStatus.Covered, file.LineVisitStatus[2]);
            Assert.Equal(LineVisitStatus.PartiallyCovered, file.LineVisitStatus[3]);
            Assert.Equal(LineVisitStatus.NotCovered, file.LineVisitStatus[5]);

            Assert.Equal(7, file.TotalBranches);
            Assert.Equal(3, file.CoveredBranches);
        }

        private static CodeFile GetFile(IEnumerable<Assembly> assemblies, string className, string fileName) => assemblies
                .Single(a => a.Name == "test").Classes
                .Single(c => c.Name == className).Files
                .Single(f => f.Path == fileName);

        private static FileAnalysis GetFileAnalysis(IEnumerable<Assembly> assemblies, string className, string fileName) => assemblies
                .Single(a => a.Name == "test").Classes
                .Single(c => c.Name == className).Files
                .Single(f => f.Path == fileName)
                .AnalyzeFile(new CachingFileReader(new LocalFileReader(), 0, null));
    }
}
