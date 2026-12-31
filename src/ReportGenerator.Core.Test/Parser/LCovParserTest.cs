using System.Collections.Generic;
using System.IO;
using System.Linq;
using NSubstitute;
using Palmmedia.ReportGenerator.Core.Parser;
using Palmmedia.ReportGenerator.Core.Parser.Analysis;
using Palmmedia.ReportGenerator.Core.Parser.FileReading;
using Palmmedia.ReportGenerator.Core.Parser.Filtering;
using Xunit;

namespace Palmmedia.ReportGenerator.Core.Test.Parser
{
    /// <summary>
    /// This is a test class for LCovParser and is intended
    /// to contain all LCovParserUnit Tests
    /// </summary>
    [Collection("FileManager")]
    public class LCovParserTest
    {
        private static readonly string FilePath = Path.Combine(FileManager.GetCSharpReportDirectory(), "lcov.info");

        private readonly ParserResult parserResult;

        public LCovParserTest()
        {
            var filter = Substitute.For<IFilter>();
            filter.IsElementIncludedInReport(Arg.Any<string>()).Returns(true);

            var lines = File.ReadAllLines(FilePath);
            this.parserResult = new LCovParser(filter, filter, filter).Parse(lines);
        }

        /// <summary>
        /// A test for SupportsBranchCoverage
        /// </summary>
        [Fact]
        public void SupportsBranchCoverage()
        {
            Assert.True(this.parserResult.SupportsBranchCoverage);
        }

        /// <summary>
        /// A test for NumberOfLineVisits
        /// </summary>
        [Fact]
        public void NumberOfLineVisitsTest()
        {
            var fileAnalysis = GetFileAnalysis(this.parserResult.Assemblies, "C:\\temp\\TestClass.cs", "C:\\temp\\TestClass.cs");
            Assert.Equal(1, fileAnalysis.Lines.Single(l => l.LineNumber == 9).LineVisits);
            Assert.Equal(-1, fileAnalysis.Lines.Single(l => l.LineNumber == 10).LineVisits);
            Assert.Equal(-1, fileAnalysis.Lines.Single(l => l.LineNumber == 11).LineVisits);
            Assert.Equal(-1, fileAnalysis.Lines.Single(l => l.LineNumber == 12).LineVisits);
            Assert.Equal(1, fileAnalysis.Lines.Single(l => l.LineNumber == 19).LineVisits);
            Assert.Equal(0, fileAnalysis.Lines.Single(l => l.LineNumber == 23).LineVisits);
            Assert.Equal(0, fileAnalysis.Lines.Single(l => l.LineNumber == 31).LineVisits);

            fileAnalysis = GetFileAnalysis(this.parserResult.Assemblies, "C:\\temp\\TestClass2.cs", "C:\\temp\\TestClass2.cs");
            Assert.Equal(3, fileAnalysis.Lines.Single(l => l.LineNumber == 13).LineVisits);
            Assert.Equal(0, fileAnalysis.Lines.Single(l => l.LineNumber == 15).LineVisits);
            Assert.Equal(0, fileAnalysis.Lines.Single(l => l.LineNumber == 19).LineVisits);
            Assert.Equal(2, fileAnalysis.Lines.Single(l => l.LineNumber == 25).LineVisits);
            Assert.Equal(1, fileAnalysis.Lines.Single(l => l.LineNumber == 31).LineVisits);
            Assert.Equal(0, fileAnalysis.Lines.Single(l => l.LineNumber == 37).LineVisits);
            Assert.Equal(4, fileAnalysis.Lines.Single(l => l.LineNumber == 54).LineVisits);
            Assert.Equal(0, fileAnalysis.Lines.Single(l => l.LineNumber == 81).LineVisits);

            fileAnalysis = GetFileAnalysis(this.parserResult.Assemblies, "C:\\temp\\PartialClass.cs", "C:\\temp\\PartialClass.cs");
            Assert.Equal(1, fileAnalysis.Lines.Single(l => l.LineNumber == 9).LineVisits);
            Assert.Equal(0, fileAnalysis.Lines.Single(l => l.LineNumber == 14).LineVisits);

            fileAnalysis = GetFileAnalysis(this.parserResult.Assemblies, "C:\\temp\\PartialClass2.cs", "C:\\temp\\PartialClass2.cs");
            Assert.Equal(1, fileAnalysis.Lines.Single(l => l.LineNumber == 9).LineVisits);
            Assert.Equal(0, fileAnalysis.Lines.Single(l => l.LineNumber == 14).LineVisits);
        }

        /// <summary>
        /// A test for LineVisitStatus
        /// </summary>
        [Fact]
        public void LineVisitStatusTest()
        {
            var fileAnalysis = GetFileAnalysis(this.parserResult.Assemblies, "C:\\temp\\TestClass.cs", "C:\\temp\\TestClass.cs");

            var line = fileAnalysis.Lines.Single(l => l.LineNumber == 1);
            Assert.Equal(LineVisitStatus.NotCoverable, line.LineVisitStatus);

            line = fileAnalysis.Lines.Single(l => l.LineNumber == 15);
            Assert.Equal(LineVisitStatus.Covered, line.LineVisitStatus);

            line = fileAnalysis.Lines.Single(l => l.LineNumber == 22);
            Assert.Equal(LineVisitStatus.NotCovered, line.LineVisitStatus);
        }

        /// <summary>
        /// A test for NumberOfFiles
        /// </summary>
        [Fact]
        public void NumberOfFilesTest()
        {
            Assert.Equal(15, this.parserResult.Assemblies.SelectMany(a => a.Classes).SelectMany(a => a.Files).Distinct().Count());
        }

        /// <summary>
        /// A test for FilesOfClass
        /// </summary>
        [Fact]
        public void FilesOfClassTest()
        {
            Assert.Single(this.parserResult.Assemblies.Single(a => a.Name == "Default").Classes.Single(c => c.Name == NormalizePath("C:\\temp\\TestClass.cs")).Files);
            Assert.Single(this.parserResult.Assemblies.Single(a => a.Name == "Default").Classes.Single(c => c.Name == NormalizePath("C:\\temp\\PartialClass.cs")).Files);
        }

        /// <summary>
        /// A test for ClassesInAssembly
        /// </summary>
        [Fact]
        public void ClassesInAssemblyTest()
        {
            Assert.Equal(15, this.parserResult.Assemblies.SelectMany(a => a.Classes).Count());
        }

        /// <summary>
        /// A test for Assemblies
        /// </summary>
        [Fact]
        public void AssembliesTest()
        {
            Assert.Single(this.parserResult.Assemblies);
        }

        /// <summary>
        /// A test for GetCoverageQuotaOfClass.
        /// </summary>
        [Fact]
        public void GetCoverableLinesOfClassTest()
        {
            Assert.Equal(20, this.parserResult.Assemblies.Single(a => a.Name == "Default").Classes.Single(c => c.Name == NormalizePath("C:\\temp\\AbstractClass.cs")).CoverableLines);
        }

        /// <summary>
        /// A test for GetCoverageQuotaOfClass.
        /// </summary>
        [Fact]
        public void GetCoverageQuotaOfClassTest()
        {
            Assert.Equal(100m, this.parserResult.Assemblies.Single(a => a.Name == "Default").Classes.Single(c => c.Name == NormalizePath("C:\\temp\\PartialClassWithAutoProperties.cs")).CoverageQuota);
        }

        /// <summary>
        /// A test for MethodMetrics
        /// </summary>
        [Fact]
        public void MethodMetricsTest()
        {
            Assert.Empty(this.parserResult.Assemblies.Single(a => a.Name == "Default").Classes.Single(c => c.Name == NormalizePath("C:\\temp\\TestClass.cs")).Files.Single(f => f.Path == NormalizePath("C:\\temp\\TestClass.cs")).MethodMetrics);
        }

        /// <summary>
        /// A test for CodeElements
        /// </summary>
        [Fact]
        public void CodeElementsTest()
        {
            var codeElements = GetFile(this.parserResult.Assemblies, "C:\\temp\\TestClass.cs", "C:\\temp\\TestClass.cs").CodeElements;
            Assert.Equal(2, codeElements.Count());

            codeElements = GetFile(this.parserResult.Assemblies, "C:\\temp\\PartialClass.cs", "C:\\temp\\PartialClass.cs").CodeElements;
            Assert.Equal(4, codeElements.Count());

            codeElements = GetFile(this.parserResult.Assemblies, "C:\\temp\\TestClass2.cs", "C:\\temp\\TestClass2.cs").CodeElements;
            Assert.Equal(12, codeElements.Count());

            codeElements = GetFile(this.parserResult.Assemblies, "C:\\temp\\AsyncClass.cs", "C:\\temp\\AsyncClass.cs").CodeElements;
            Assert.Single(codeElements);
            Assert.Equal("System.Void Test.AsyncClass/<SendAsync>d__0::MoveNext()", codeElements.First().Name);
        }

        private static string NormalizePath(string path) => path.Replace('\\', Path.DirectorySeparatorChar);

        private static CodeFile GetFile(IEnumerable<Assembly> assemblies, string className, string fileName) => assemblies
                .Single(a => a.Name == "Default").Classes
                .Single(c => c.Name == NormalizePath(className)).Files
                .Single(f => f.Path == NormalizePath(fileName));

        /// <summary>
        /// A test for DA lines with a checksum (DA:<line>,<count>,<checksum>)
        /// </summary>
        [Fact]
        public void LineVisitsWithChecksumTest()
        {
            var filter = Substitute.For<IFilter>();
            filter.IsElementIncludedInReport(Arg.Any<string>()).Returns(true);

            string[] lines =
            {
                "SF:util.c",
                "DA:2,3,a1b2c3",
                "DA:4,0,d4e5f6",
                "end_of_record"
            };

            var parserResult = new LCovParser(filter, filter, filter).Parse(lines);

            var @class = parserResult.Assemblies.Single().Classes.Single();
            Assert.Equal(2, @class.CoverableLines);
            Assert.Equal(1, @class.CoveredLines);
        }

        /// <summary>
        /// A test for FN lines with an end line (FN:<start>,<end>,<name>)
        /// </summary>
        [Fact]
        public void CodeElementsWithEndLineTest()
        {
            var filter = Substitute.For<IFilter>();
            filter.IsElementIncludedInReport(Arg.Any<string>()).Returns(true);

            string[] lines =
            {
                "SF:mod.py",
                "FN:1,2,used",
                "FNDA:1,used",
                "FN:4,5,unused",
                "FNDA:0,unused",
                "DA:1,1",
                "DA:2,1",
                "DA:4,1",
                "DA:5,0",
                "DA:7,1",
                "end_of_record"
            };

            var parserResult = new LCovParser(filter, filter, filter).Parse(lines);

            var codeElements = parserResult.Assemblies.Single().Classes.Single().Files.Single().CodeElements.ToList();
            Assert.Equal(new[] { "used", "unused" }, codeElements.Select(c => c.Name));
            Assert.Equal(2, codeElements[0].LastLine);
            Assert.Equal(5, codeElements[1].LastLine);
            Assert.Equal(0, codeElements[1].CoverageQuota);
        }

        /// <summary>
        /// C++ templates and JavaScript arrow functions often start in the same line.
        /// </summary>
        [Fact]
        public void FunctionsStartingInSameLine()
        {
            var filter = Substitute.For<IFilter>();
            filter.IsElementIncludedInReport(Arg.Any<string>()).Returns(true);

            string[] lines =
            {
                "SF:sample.cpp",
                "FN:1,max<int>",
                "FN:1,max<long>",
                "FN:1,max<char>",
                "FN:5,main",
                "FNDA:3,max<int>",
                "FNDA:0,max<long>",
                "FNDA:2,max<char>",
                "FNDA:1,main",
                "FNF:4",
                "FNH:3",
                "DA:1,5",
                "DA:2,5",
                "DA:5,1",
                "end_of_record"
            };

            var result = new LCovParser(filter, filter, filter).Parse(lines);

            var methods = result.Assemblies.Single().Classes.Single().Files.Single().CodeElements.ToList();
            Assert.Equal(new decimal?[] { 100, 0, 100, 100 }, methods.Select(m => m.CoverageQuota));
            Assert.Equal(4, methods[0].LastLine);
            Assert.Equal(4, methods[2].LastLine);
            Assert.Equal(3, new SummaryResult(result).CoveredCodeElements);

            // The second record of the same file is merged
            result = new LCovParser(filter, filter, filter).Parse(lines.Concat(lines).ToArray());
            Assert.Equal(3, new SummaryResult(result).CoveredCodeElements);
        }

        /// <summary>
        /// The function definitions are not always sorted by line.
        /// </summary>
        [Fact]
        public void FunctionsNotSortedByLine()
        {
            var filter = Substitute.For<IFilter>();
            filter.IsElementIncludedInReport(Arg.Any<string>()).Returns(true);

            string[] lines =
            {
                "SF:sample.js",
                "FN:4,second",
                "FN:1,first",
                "FNDA:1,second",
                "FNDA:1,first",
                "DA:1,1",
                "DA:2,1",
                "DA:4,1",
                "DA:5,0",
                "end_of_record"
            };

            var result = new LCovParser(filter, filter, filter).Parse(lines);

            var second = result.Assemblies.Single().Classes.Single().Files.Single().CodeElements.Single(m => m.Name == "second");
            Assert.Equal(5, second.LastLine);
            Assert.Equal(50, second.CoverageQuota);
        }

        /// <summary>
        /// FNDA records may be in a different order than the function definitions.
        /// </summary>
        [Fact]
        public void FunctionHitsMatchByName()
        {
            var filter = Substitute.For<IFilter>();
            filter.IsElementIncludedInReport(Arg.Any<string>()).Returns(true);

            string[] lines =
            {
                "SF:sample.cpp",
                "FN:1,used",
                "FN:2,unused(int,int)",
                "FNDA:0,unused(int,int)",
                "FNDA:8,used",
                "DA:1,8",
                "DA:2,1",
                "DA:3,0",
                "end_of_record"
            };

            var result = new LCovParser(filter, filter, filter).Parse(lines);
            var methods = result.Assemblies.Single().Classes.Single().Files.Single().CodeElements.ToList();
            Assert.Equal(100, methods[0].CoverageQuota);
            Assert.Equal(0, methods[1].CoverageQuota);
        }

        /// <summary>
        /// LLVM includes the source filename in local function names.
        /// </summary>
        [Fact]
        public void NumericFilenamePrefixIsNotAnEndLine()
        {
            var filter = Substitute.For<IFilter>();
            filter.IsElementIncludedInReport(Arg.Any<string>()).Returns(true);

            string[] lines =
            {
                "SF:2,book.c",
                "FN:1,main",
                "FN:2,2,book.c:used",
                "FN:2,2,book.c:idle",
                "FNDA:1,main",
                "FNDA:1,2,book.c:used",
                "FNDA:0,2,book.c:idle",
                "FNF:3",
                "FNH:2",
                "DA:1,1",
                "DA:2,1",
                "end_of_record"
            };

            var result = new LCovParser(filter, filter, filter).Parse(lines);
            var summary = new SummaryResult(result);
            Assert.Equal(2, summary.CoveredCodeElements);
            Assert.Equal(3, summary.TotalCodeElements);
            var methods = result.Assemblies.Single().Classes.Single().Files.Single().CodeElements;
            Assert.Equal(0, methods.Single(m => m.Name == "2,book.c:idle").CoverageQuota);
            Assert.Equal(100, methods.Single(m => m.Name == "2,book.c:used").CoverageQuota);
        }

        /// <summary>
        /// Identical FN text can also describe a real end line.
        /// </summary>
        [Fact]
        public void NumericPrefixRespectsOtherDefinitions()
        {
            var filter = Substitute.For<IFilter>();
            filter.IsElementIncludedInReport(Arg.Any<string>()).Returns(true);

            foreach (bool explicitEnds in new[] { false, true })
            {
                string[] lines =
                {
                    "SF:sample.c",
                    "FN:2,2,book.c:idle",
                    explicitEnds ? "FN:3,3,2,book.c:idle" : "FN:3,book.c:idle",
                    "FNDA:0,2,book.c:idle",
                    "FNDA:1,book.c:idle",
                    "DA:2,1",
                    "DA:3,1",
                    "end_of_record"
                };

                var result = new LCovParser(filter, filter, filter).Parse(lines);
                var methods = result.Assemblies.Single().Classes.Single().Files.Single().CodeElements;
                var prefixed = methods.Single(m => m.Name == "2,book.c:idle");
                Assert.Equal(explicitEnds ? 3 : 2, prefixed.FirstLine);
                Assert.Equal(0, prefixed.CoverageQuota);
                Assert.Equal(100, methods.Single(m => m.Name == "book.c:idle").CoverageQuota);
            }
        }

        /// <summary>
        /// A second definition with an explicit end line can supply the shorter name.
        /// </summary>
        [Fact]
        public void MixedDefinitionsUseBothHitNames()
        {
            var filter = Substitute.For<IFilter>();
            filter.IsElementIncludedInReport(Arg.Any<string>()).Returns(true);

            string[] lines =
            {
                "SF:sample.c",
                "FN:1,2,book.c:idle",
                "FN:3,4,book.c:idle",
                "FNDA:1,book.c:idle",
                "FNDA:0,2,book.c:idle",
                "DA:1,1",
                "DA:2,1",
                "DA:3,1",
                "DA:4,1",
                "end_of_record",
            };

            var result = new LCovParser(filter, filter, filter).Parse(lines);
            var methods = result.Assemblies.Single().Classes.Single().Files.Single().CodeElements;
            Assert.Equal(1, new SummaryResult(result).CoveredCodeElements);
            Assert.Equal(0, methods.Single(m => m.Name == "2,book.c:idle").CoverageQuota);
            Assert.Equal(4, methods.Single(m => m.Name == "book.c:idle").LastLine);
        }

        private static FileAnalysis GetFileAnalysis(IEnumerable<Assembly> assemblies, string className, string fileName) =>
            GetFile(assemblies, className, fileName)
                .AnalyzeFile(new CachingFileReader(new LocalFileReader(new[] { FileManager.GetCSharpCodeDirectory() }, false), 0, null));
    }
}
