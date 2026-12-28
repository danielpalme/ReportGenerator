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
    /// This is a test class for CoberturaParser and is intended
    /// to contain all CoberturaParser Unit Tests
    /// </summary>
    [Collection("FileManager")]
    public class CoberturaParserTest
    {
        private static readonly string FilePathJavaReport = Path.Combine(FileManager.GetJavaReportDirectory(), "Cobertura2.1.1.xml");
        private static readonly string FilePathCSharpReport = Path.Combine(FileManager.GetCSharpReportDirectory(), "Cobertura_coverlet.xml");
        private static readonly string FilePathSwiftReport = Path.Combine(FileManager.GetOtherReportsDirectory(), "Cobertura_Swift.xml");
        private static readonly string FilePathDotnetCoverageReport = Path.Combine(FileManager.GetCSharpReportDirectory(), "Cobertura_dotnet-coverage.xml");

        private readonly ParserResult javaParserResult;
        private readonly ParserResult csharpParserResult;
        private readonly ParserResult swiftParserResult;
        private readonly ParserResult dotnetCoverageParserResult;

        public CoberturaParserTest()
        {
            this.javaParserResult = ParseReport(FilePathJavaReport);

            this.csharpParserResult = ParseReport(FilePathCSharpReport);

            this.swiftParserResult = ParseReport(FilePathSwiftReport);

            this.dotnetCoverageParserResult = ParseReport(FilePathDotnetCoverageReport);
        }

        /// <summary>
        /// A test for SupportsBranchCoverage
        /// </summary>
        [Fact]
        public void SupportsBranchCoverage()
        {
            Assert.True(this.javaParserResult.SupportsBranchCoverage);
        }

        /// <summary>
        /// A test for NumberOfLineVisits
        /// </summary>
        [Fact]
        public void NumberOfLineVisitsTest()
        {
            var fileAnalysis = GetFileAnalysis(this.javaParserResult.Assemblies, "test.TestClass", "C:\\temp\\test\\TestClass.java");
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
            var fileAnalysis = GetFileAnalysis(this.javaParserResult.Assemblies, "test.TestClass", "C:\\temp\\test\\TestClass.java");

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
            Assert.Equal(7, this.javaParserResult.Assemblies.SelectMany(a => a.Classes).SelectMany(a => a.Files).Distinct().Count());
        }

        /// <summary>
        /// A test for FilesOfClass
        /// </summary>
        [Fact]
        public void FilesOfClassTest()
        {
            Assert.Single(this.javaParserResult.Assemblies.Single(a => a.Name == "test").Classes.Single(c => c.Name == "test.TestClass").Files);
            Assert.Single(this.javaParserResult.Assemblies.Single(a => a.Name == "test").Classes.Single(c => c.Name == "test.GenericClass").Files);
        }

        /// <summary>
        /// A test for ClassesInAssembly
        /// </summary>
        [Fact]
        public void ClassesInAssemblyTest()
        {
            Assert.Equal(7, this.javaParserResult.Assemblies.SelectMany(a => a.Classes).Count());
        }

        /// <summary>
        /// A test for ClassesInAssembly (Microsoft CodeCoverage)
        /// </summary>
        [Fact]
        public void ClassesInAssemblyTest_2()
        {
            var classes = this.dotnetCoverageParserResult.Assemblies.SelectMany(a => a.Classes).ToArray();
            Assert.Equal(21, classes.Length);
            Assert.Equal(21, classes.Select(c => c.Name).Distinct().Count());

            // Compiler generated classes of generic methods belong to their class
            var @class = classes.Single(c => c.Name == "Test.ClassWithLocalFunctions.MyNestedClass<T1, T2>");
            Assert.Equal(9, @class.CoverableLines);
            Assert.Equal(9, @class.CoveredLines);
            Assert.Equal(4, @class.Files.Single().MethodMetrics.Count());

            // Generic class without own class element
            @class = classes.Single(c => c.Name == "Test.GenericAsyncClass<T>");
            Assert.Equal(2, @class.CoverableLines);
            Assert.Equal(2, @class.CoveredLines);
        }

        /// <summary>
        /// A test for Assemblies
        /// </summary>
        [Fact]
        public void AssembliesTest()
        {
            Assert.Equal(2, this.javaParserResult.Assemblies.Count);
        }

        /// <summary>
        /// A test for GetCoverageQuotaOfClass.
        /// </summary>
        [Fact]
        public void GetCoverableLinesOfClassTest()
        {
            Assert.Equal(3, this.javaParserResult.Assemblies.Single(a => a.Name == "test").Classes.Single(c => c.Name == "test.AbstractClass").CoverableLines);
        }

        /// <summary>
        /// A test for MethodMetrics
        /// </summary>
        [Fact]
        public void MethodMetricsTest()
        {
            var metrics = this.javaParserResult.Assemblies.Single(a => a.Name == "test").Classes.Single(c => c.Name == "test.TestClass").Files.Single(f => f.Path == "C:\\temp\\test\\TestClass.java".Replace('\\', Path.DirectorySeparatorChar)).MethodMetrics.ToArray();

            Assert.Equal(4, metrics.Count());

            var initMethodMetric = metrics.First();
            Assert.Equal("<init>()V", initMethodMetric.FullName);
            Assert.Equal(4, initMethodMetric.Metrics.Count());

            var complexityMetric = initMethodMetric.Metrics.Single(m => m.MetricType == MetricType.CodeQuality && m.Abbreviation == "cc");
            Assert.Equal("Cyclomatic complexity", complexityMetric.Name);
            Assert.Equal(0, complexityMetric.Value);

            var lineCoverageMetric = initMethodMetric.Metrics.Single(m => m.MetricType == MetricType.CoveragePercentual && m.Abbreviation == "cov");
            Assert.Equal("Line coverage", lineCoverageMetric.Name);
            Assert.Equal(100.0M, lineCoverageMetric.Value);

            var branchCoverageMetric = initMethodMetric.Metrics.Single(m => m.MetricType == MetricType.CoveragePercentual && m.Abbreviation == "bcov");
            Assert.Equal("Branch coverage", branchCoverageMetric.Name);
            Assert.Equal(100.0M, branchCoverageMetric.Value);

            var crapScoreMetric = initMethodMetric.Metrics.Single(m => m.MetricType == MetricType.CodeQuality && m.Abbreviation == "crp");
            Assert.Equal("Crap Score", crapScoreMetric.Name);
            Assert.Equal(0M, crapScoreMetric.Value);
        }

        /// <summary>
        /// A test for MethodMetrics
        /// </summary>
        [Theory]
        [InlineData("Test", "Test.AbstractClass", "C:\\temp\\AbstractClass.cs", ".ctor()", 1, 1, 100, 100, 1)]
        [InlineData("Test", "Test.AbstractClass_SampleImpl1", "C:\\temp\\AbstractClass.cs", "Method1()", 3, 1, 0, 100, 2)]
        [InlineData("Test", "Test.PartialClass", "C:\\temp\\PartialClass.cs", "set_SomeProperty(System.Int32)", 4, 2, 66.66, 50, 2)]
        [InlineData("Test", "Test.Program", "C:\\temp\\Program.cs", "Main(System.String[])", 4, 1, 90.00, 100, 1.00)]
        [InlineData("Test", "Test.TestClass", "C:\\temp\\TestClass.cs", "SampleFunction()", 7, 4, 80, 50, 4)]
        public void MethodMetricsTest_2(string assemblyName, string className, string filePath, string methodName, int expectedMethodMetrics, double expectedComplexity, double expectedLineCoverage, double expectedBranchCoverage, double expectedCrapScore)
        {
            var methodMetrics = csharpParserResult
                .Assemblies.Single(a => a.Name == assemblyName)
                .Classes.Single(c => c.Name == className)
                .Files.Single(f => f.Path == filePath.Replace('\\', Path.DirectorySeparatorChar))
                .MethodMetrics.ToArray();

            Assert.Equal(expectedMethodMetrics, methodMetrics.Length);

            var methodMetric = methodMetrics.First(m => m.FullName == methodName);
            Assert.Equal(methodName, methodMetric.FullName);
            Assert.Equal(4, methodMetric.Metrics.Count());

            var complexityMetric = methodMetric.Metrics.Single(m => m.MetricType == MetricType.CodeQuality && m.Abbreviation == "cc");
            Assert.Equal("Cyclomatic complexity", complexityMetric.Name);
            Assert.True(complexityMetric.Value.HasValue);
            Assert.Equal((decimal)expectedComplexity, complexityMetric.Value);

            var lineCoverageMetric = methodMetric.Metrics.Single(m => m.MetricType == MetricType.CoveragePercentual && m.Abbreviation == "cov");
            Assert.Equal("Line coverage", lineCoverageMetric.Name);
            Assert.True(lineCoverageMetric.Value.HasValue);
            Assert.Equal((decimal)expectedLineCoverage, lineCoverageMetric.Value.Value, 2);

            var branchCoverageMetric = methodMetric.Metrics.Single(m => m.MetricType == MetricType.CoveragePercentual && m.Abbreviation == "bcov");
            Assert.Equal("Branch coverage", branchCoverageMetric.Name);
            Assert.True(branchCoverageMetric.Value.HasValue);
            Assert.Equal((decimal)expectedBranchCoverage, branchCoverageMetric.Value.Value, 2);

            var crapScoreMetric = methodMetric.Metrics.Single(m => m.MetricType == MetricType.CodeQuality && m.Abbreviation == "crp");
            Assert.Equal("Crap Score", crapScoreMetric.Name);
            Assert.True(crapScoreMetric.Value.HasValue);
            Assert.Equal((decimal)expectedCrapScore, crapScoreMetric.Value.Value, 2);
        }

        /// <summary>
        /// A test for Swift MethodMetrics
        /// </summary>
        [Theory]
        [InlineData("ComponentsTests/app", "ComponentsTests", "test_folder/firstTest.swift", "static URL.currentApplicationSupport.getter", 2, 0, 0, 100, 0)]
        [InlineData("ComponentsTests/app", "ComponentsTests", "test_folder/firstTest.swift", "implicit closure #1 in static URL.currentApplicationSupport.getter", 2, 0, 100, 100, 0)]
        public void MethodMetricsTest_3(string assemblyName, string className, string filePath, string methodName, int expectedMethodMetrics, double expectedComplexity, double expectedLineCoverage, double expectedBranchCoverage, double expectedCrapScore)
        {
            var methodMetrics = swiftParserResult
                .Assemblies.Single(a => a.Name == assemblyName)
                .Classes.Single(c => c.Name == className)
                .Files.Single(f => f.Path == filePath)
                .MethodMetrics.ToArray();

            Assert.Equal(expectedMethodMetrics, methodMetrics.Length);

            var methodMetric = methodMetrics.First(m => m.FullName == methodName);
            Assert.Equal(methodName, methodMetric.FullName);
            Assert.Equal(4, methodMetric.Metrics.Count());

            var complexityMetric = methodMetric.Metrics.Single(m => m.MetricType == MetricType.CodeQuality && m.Abbreviation == "cc");
            Assert.Equal("Cyclomatic complexity", complexityMetric.Name);
            Assert.True(complexityMetric.Value.HasValue);
            Assert.Equal((decimal)expectedComplexity, complexityMetric.Value);

            var lineCoverageMetric = methodMetric.Metrics.Single(m => m.MetricType == MetricType.CoveragePercentual && m.Abbreviation == "cov");
            Assert.Equal("Line coverage", lineCoverageMetric.Name);
            Assert.True(lineCoverageMetric.Value.HasValue);
            Assert.Equal((decimal)expectedLineCoverage, lineCoverageMetric.Value);

            var branchCoverageMetric = methodMetric.Metrics.Single(m => m.MetricType == MetricType.CoveragePercentual && m.Abbreviation == "bcov");
            Assert.Equal("Branch coverage", branchCoverageMetric.Name);
            Assert.True(branchCoverageMetric.Value.HasValue);
            Assert.Equal((decimal)expectedBranchCoverage, branchCoverageMetric.Value);

            var crapScoreMetric = methodMetric.Metrics.Single(m => m.MetricType == MetricType.CodeQuality && m.Abbreviation == "crp");
            Assert.Equal("Crap Score", crapScoreMetric.Name);
            Assert.True(crapScoreMetric.Value.HasValue);
            Assert.Equal((decimal)expectedCrapScore, crapScoreMetric.Value);
        }

        /// <summary>
        /// A test for CodeElements
        /// </summary>
        [Fact]
        public void CodeElementsTest()
        {
            var codeElements = GetFile(this.javaParserResult.Assemblies, "test.TestClass", "C:\\temp\\test\\TestClass.java").CodeElements;
            Assert.Equal(4, codeElements.Count());
        }

        /// <summary>
        /// A test for the compiler generated class of a generic method (Microsoft CodeCoverage)
        /// </summary>
        [Fact]
        public void CompilerGeneratedClassOfGenericMethodTest()
        {
            var assembly = ParseClasses(
                CreateClass("Fixture.Factory", "Factory.cs", 10, 1, 1, 1),
                CreateClass("Fixture.Factory.<SendAsync>d__1<T>", "Factory.cs", 20, 1, 1, 1, 0));

            var @class = Assert.Single(assembly.Classes);
            Assert.Equal("Fixture.Factory", @class.Name);
            Assert.Equal(7, @class.CoverableLines);
            Assert.Equal(6, @class.CoveredLines);
        }

        /// <summary>
        /// A test for the compiler generated classes of several generic methods (Microsoft CodeCoverage)
        /// </summary>
        [Fact]
        public void CompilerGeneratedClassesOfSeveralGenericMethodsTest()
        {
            var assembly = ParseClasses(
                CreateClass("Fixture.Factory", "Factory.cs", 10, 1, 1, 1),
                CreateClass("Fixture.Factory.<SendAsync>d__1<T>", "Factory.cs", 20, 1, 1, 1, 0),
                CreateClass("Fixture.Factory.<SendAsync>d__2<T, U>", "Factory.cs", 30, 1, 1, 0));

            var @class = Assert.Single(assembly.Classes);
            Assert.Equal("Fixture.Factory", @class.Name);
            Assert.Equal(10, @class.CoverableLines);
            Assert.Equal(8, @class.CoveredLines);
        }

        /// <summary>
        /// A test for the closure class of a generic method (Microsoft CodeCoverage and coverlet)
        /// </summary>
        [Theory]
        [InlineData("Fixture.Factory.<>c__2<T>")]
        [InlineData("Fixture.Factory/<>c__2<T>")]
        [InlineData("Fixture.Factory/<>c__2`1")]
        public void ClosureClassOfGenericMethodTest(string closureClassName)
        {
            var assembly = ParseClasses(
                CreateClass("Fixture.Factory", "Factory.cs", 10, 1, 1, 1),
                CreateClass(closureClassName, "Factory.cs", 20, 1, 0));

            var @class = Assert.Single(assembly.Classes);
            Assert.Equal("Fixture.Factory", @class.Name);
            Assert.Equal(5, @class.CoverableLines);
            Assert.Equal(4, @class.CoveredLines);
        }

        /// <summary>
        /// A test for the compiler generated classes of a class without own class element (Microsoft CodeCoverage)
        /// </summary>
        [Fact]
        public void CompilerGeneratedClassesWithoutDeclaringClassTest()
        {
            var assembly = ParseClasses(
                CreateClass("Fixture.Class1.<Method1>d__0", "Class1.cs", 10, 1, 1),
                CreateClass("Fixture.Class1.<Method2>d__1<T>", "Class1.cs", 20, 1, 0),
                CreateClass("Fixture.Class1.<Method3>d__2<T, TU>", "Class1.cs", 30, 0, 0));

            var @class = Assert.Single(assembly.Classes);
            Assert.Equal("Fixture.Class1", @class.Name);
            Assert.Equal(6, @class.CoverableLines);
            Assert.Equal(3, @class.CoveredLines);
        }

        /// <summary>
        /// A test for the compiler generated classes of a class without own class element (Microsoft CodeCoverage)
        /// </summary>
        [Fact]
        public void CompilerGeneratedClassesWithoutDeclaringClassTest_2()
        {
            var assembly = ParseClasses(
                CreateClass("Fixture.Extensions.<GetAsync>d__0<T>", "Extensions.cs", 10, 1, 1),
                CreateClass("Fixture.Extensions.<PostAsync>d__1<TRequest, TResult>", "Extensions.cs", 20, 1, 0));

            var @class = Assert.Single(assembly.Classes);
            Assert.Equal("Fixture.Extensions", @class.Name);
            Assert.Equal(4, @class.CoverableLines);
            Assert.Equal(3, @class.CoveredLines);
        }

        /// <summary>
        /// A test for a generic class with nested classes (Microsoft CodeCoverage)
        /// </summary>
        [Fact]
        public void GenericClassWithNestedClassesTest()
        {
            var assembly = ParseClasses(
                CreateClass("Fixture.Repository<TKey>", "Repository.cs", 10, 1, 1, 1),
                CreateClass("Fixture.Repository.<LoadAsync>d__3<TKey>", "Repository.cs", 20, 1, 1, 0),
                CreateClass("Fixture.Repository.<QueryAsync>d__4<TKey, TResult>", "Repository.cs", 30, 1, 0),
                CreateClass("Fixture.Repository.Options<TKey>", "Repository.cs", 40, 1, 1),
                CreateClass("Fixture.Repository.Options.<SaveAsync>d__0<TKey>", "Repository.cs", 50, 1, 0, 0),
                CreateClass("Fixture.Repository.Entry<TKey, TValue>", "Repository.cs", 60, 1, 1),
                CreateClass("Fixture.Repository.Entry.<>c<TKey, TValue>", "Repository.cs", 70, 1, 0));

            Assert.Equal(3, assembly.Classes.Count());
            Assert.Equal(17, assembly.CoverableLines);
            Assert.Equal(12, assembly.CoveredLines);

            var @class = assembly.Classes.Single(c => c.Name == "Fixture.Repository<TKey>");
            Assert.Equal(8, @class.CoverableLines);
            Assert.Equal(6, @class.CoveredLines);

            @class = assembly.Classes.Single(c => c.Name == "Fixture.Repository.Options<TKey>");
            Assert.Equal(5, @class.CoverableLines);
            Assert.Equal(3, @class.CoveredLines);

            @class = assembly.Classes.Single(c => c.Name == "Fixture.Repository.Entry<TKey, TValue>");
            Assert.Equal(4, @class.CoverableLines);
            Assert.Equal(3, @class.CoveredLines);
        }

        /// <summary>
        /// A test for a nested class (Microsoft CodeCoverage)
        /// </summary>
        [Fact]
        public void NestedClassTest()
        {
            var assembly = ParseClasses(
                CreateClass("Fixture.Factory", "Factory.cs", 10, 1, 1, 1),
                CreateClass("Fixture.Factory.<SendAsync>d__1<T>", "Factory.cs", 20, 1, 1, 1, 0),
                CreateClass("Fixture.Factory.<SendAsync>d__2<T, U>", "Factory.cs", 30, 1, 1, 0),
                CreateClass("Fixture.Factory.Options", "Factory.cs", 40, 1, 0),
                CreateClass("Fixture.Factory.Options.<>c", "Factory.cs", 50, 1, 0));

            Assert.Equal(2, assembly.Classes.Count());
            Assert.Equal(14, assembly.CoverableLines);
            Assert.Equal(10, assembly.CoveredLines);

            var @class = assembly.Classes.Single(c => c.Name == "Fixture.Factory");
            Assert.Equal(10, @class.CoverableLines);
            Assert.Equal(8, @class.CoveredLines);

            @class = assembly.Classes.Single(c => c.Name == "Fixture.Factory.Options");
            Assert.Equal(4, @class.CoverableLines);
            Assert.Equal(2, @class.CoveredLines);
        }

        /// <summary>
        /// A test for a nested class (coverlet)
        /// </summary>
        [Fact]
        public void NestedClassTest_2()
        {
            var assembly = ParseClasses(
                CreateClass("Fixture.Factory", "Factory.cs", 10, 1, 1, 1),
                CreateClass("Fixture.Factory/<SendAsync>d__1`1", "Factory.cs", 20, 1, 1, 1, 0),
                CreateClass("Fixture.Factory/<SendAsync>d__2`2", "Factory.cs", 30, 1, 1, 0),
                CreateClass("Fixture.Factory/Options", "Factory.cs", 40, 1, 0),
                CreateClass("Fixture.Factory/Options/<>c", "Factory.cs", 50, 1, 0));

            var @class = Assert.Single(assembly.Classes);
            Assert.Equal("Fixture.Factory", @class.Name);
            Assert.Equal(14, @class.CoverableLines);
            Assert.Equal(10, @class.CoveredLines);
        }

        /// <summary>
        /// A test for the nested classes of a report generated by Microsoft CodeCoverage
        /// </summary>
        [Fact]
        public void NestedClassTest_3()
        {
            // Every line is counted once: The report contains 215 different lines of this assembly, 152 of them are covered
            var assembly = this.dotnetCoverageParserResult.Assemblies.Single(a => a.Name == "Test");
            Assert.Equal(215, assembly.CoverableLines);
            Assert.Equal(152, assembly.CoveredLines);

            var @class = assembly.Classes.Single(c => c.Name == "Test.TestClass");
            Assert.Equal(27, @class.CoverableLines);
            Assert.Equal(24, @class.CoveredLines);
            Assert.Equal(4, @class.Files.Single().MethodMetrics.Count());

            @class = assembly.Classes.Single(c => c.Name == "Test.TestClass.NestedClass");
            Assert.Equal(6, @class.CoverableLines);
            Assert.Equal(0, @class.CoveredLines);

            @class = assembly.Classes.Single(c => c.Name == "Test.Program");
            Assert.Equal(35, @class.CoverableLines);
            Assert.Equal(32, @class.CoveredLines);

            @class = assembly.Classes.Single(c => c.Name == "Test.Program.EchoHandler");
            Assert.Equal(7, @class.CoverableLines);
            Assert.Equal(7, @class.CoveredLines);
        }

        /// <summary>
        /// A test for a partial class in several files with a generic method (Microsoft CodeCoverage)
        /// </summary>
        [Fact]
        public void PartialClassInSeveralFilesTest()
        {
            var assembly = ParseClasses(
                CreateClass("Fixture.Partial", "Partial.cs", 10, 1, 1, 0),
                CreateClass("Fixture.Partial", "Partial.Async.cs", 10, 1, 1),
                CreateClass("Fixture.Partial.<RunAsync>d__0<T>", "Partial.Async.cs", 20, 1, 0));

            var @class = Assert.Single(assembly.Classes);
            Assert.Equal("Fixture.Partial", @class.Name);
            Assert.Equal(2, @class.Files.Count());
            Assert.Equal(7, @class.CoverableLines);
            Assert.Equal(5, @class.CoveredLines);
            Assert.Equal(3, @class.Files.Single(f => f.Path == "Partial.cs").CoverableLines);
            Assert.Equal(4, @class.Files.Single(f => f.Path == "Partial.Async.cs").CoverableLines);
        }

        /// <summary>
        /// A test for classes without generic types (Microsoft CodeCoverage for C# and Visual Basic, coverlet and Cobertura)
        /// </summary>
        [Fact]
        public void ClassesWithoutGenericTypesTest()
        {
            var assembly = ParseClasses(
                CreateClass("Fixture.Plain", "Plain.cs", 10, 1, 1),
                CreateClass("Fixture.Plain.<RunAsync>d__0", "Plain.cs", 20, 1, 0),
                CreateClass("Fixture.Plain.<>c", "Plain.cs", 30, 0),
                CreateClass("Fixture.Basic", "Basic.vb", 10, 1, 1),
                CreateClass("Fixture.Basic.VB$StateMachine_1_RunAsync", "Basic.vb", 20, 1, 0),
                CreateClass("Fixture.Basic._Closure$__", "Basic.vb", 30, 0),
                CreateClass("Fixture.Slash", "Slash.cs", 10, 1, 1),
                CreateClass("Fixture.Slash/<RunAsync>d__0", "Slash.cs", 20, 1, 0),
                CreateClass("Fixture.Slash/Nested", "Slash.cs", 30, 0),
                CreateClass("Fixture.Dollar", "Dollar.java", 10, 1, 1),
                CreateClass("Fixture.Dollar$Inner", "Dollar.java", 20, 1, 0),
                CreateClass("Fixture.Dollar$1", "Dollar.java", 30, 0));

            Assert.Equal(4, assembly.Classes.Count());
            Assert.Equal(20, assembly.CoverableLines);
            Assert.Equal(12, assembly.CoveredLines);

            foreach (var className in new[] { "Fixture.Plain", "Fixture.Basic", "Fixture.Slash", "Fixture.Dollar" })
            {
                var @class = assembly.Classes.Single(c => c.Name == className);
                Assert.Equal(5, @class.CoverableLines);
                Assert.Equal(3, @class.CoveredLines);
            }
        }

        /// <summary>
        /// A test for RawMode
        /// </summary>
        [Fact]
        public void RawModeTest()
        {
            var assembly = ParseClasses(
                true,
                CreateClass("Fixture.Factory", "Factory.cs", 10, 1, 1, 1),
                CreateClass("Fixture.Factory.<SendAsync>d__1<T>", "Factory.cs", 20, 1, 1, 1, 0),
                CreateClass("Fixture.Factory.<SendAsync>d__2<T, U>", "Factory.cs", 30, 1, 1, 0),
                CreateClass("Fixture.Factory.Options", "Factory.cs", 40, 1, 0));

            Assert.Equal(4, assembly.Classes.Count());
            Assert.Equal(12, assembly.CoverableLines);
            Assert.Equal(9, assembly.CoveredLines);

            Assert.Equal(3, assembly.Classes.Single(c => c.Name == "Fixture.Factory").CoverableLines);
            Assert.Equal(4, assembly.Classes.Single(c => c.Name == "Fixture.Factory.<SendAsync>d__1<T>").CoverableLines);
            Assert.Equal(3, assembly.Classes.Single(c => c.Name == "Fixture.Factory.<SendAsync>d__2<T, U>").CoverableLines);
            Assert.Equal(2, assembly.Classes.Single(c => c.Name == "Fixture.Factory.Options").CoverableLines);
        }

        private static CodeFile GetFile(IEnumerable<Assembly> assemblies, string className, string fileName) => assemblies
                .Single(a => a.Name == "test").Classes
                .Single(c => c.Name == className).Files
                .Single(f => f.Path == fileName.Replace('\\', Path.DirectorySeparatorChar));

        private static FileAnalysis GetFileAnalysis(IEnumerable<Assembly> assemblies, string className, string fileName) =>
            GetFile(assemblies, className, fileName)
                .AnalyzeFile(new CachingFileReader(new LocalFileReader(new[] { FileManager.GetJavaCodeDirectory() }, false), 0, null));

        private static ParserResult ParseReport(string filePath)
        {
            var filter = Substitute.For<IFilter>();
            filter.IsElementIncludedInReport(Arg.Any<string>()).Returns(true);

            var report = XDocument.Load(filePath);
            new CoberturaReportPreprocessor().Execute(report);
            return new CoberturaParser(filter, filter, filter).Parse(report.Root);
        }

        private static Assembly ParseClasses(params XElement[] classes) => ParseClasses(false, classes);

        private static Assembly ParseClasses(bool rawMode, params XElement[] classes)
        {
            var filter = Substitute.For<IFilter>();
            filter.IsElementIncludedInReport(Arg.Any<string>()).Returns(true);

            var report = new XDocument(
                new XElement(
                    "coverage",
                    new XElement("sources"),
                    new XElement(
                        "packages",
                        new XElement(
                            "package",
                            new XAttribute("name", "Fixture"),
                            new XElement("classes", classes)))));

            new CoberturaReportPreprocessor().Execute(report);
            var parser = new CoberturaParser(filter, filter, filter)
            {
                RawMode = rawMode
            };

            return parser.Parse(report.Root).Assemblies.Single();
        }

        private static XElement CreateClass(string name, string fileName, int firstLine, params int[] hits)
        {
            var lines = hits
                .Select((h, i) => new XElement(
                    "line",
                    new XAttribute("number", firstLine + i),
                    new XAttribute("hits", h),
                    new XAttribute("branch", "False")))
                .ToArray();

            return new XElement(
                "class",
                new XAttribute("name", name),
                new XAttribute("filename", fileName),
                new XElement("methods"),
                new XElement("lines", lines));
        }
    }
}
