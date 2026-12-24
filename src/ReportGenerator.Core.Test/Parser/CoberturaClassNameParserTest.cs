using System.Linq;
using Palmmedia.ReportGenerator.Core.Parser;
using Xunit;

namespace Palmmedia.ReportGenerator.Core.Test.Parser
{
    public class CoberturaClassNameParserTest
    {
        [Theory]
        // RawMode
        [InlineData(
            "Test.ClassWithLocalFunctions`1/MyNestedClass`1/&lt;&gt;c__DisplayClass4_0`1/&lt;&lt;MyAsyncMethod&gt;g__MyAsyncLocalFunction|0&gt;d`1",
            true,
            "Test.ClassWithLocalFunctions`1/MyNestedClass`1/&lt;&gt;c__DisplayClass4_0`1/&lt;&lt;MyAsyncMethod&gt;g__MyAsyncLocalFunction|0&gt;d`1",
            "Test.ClassWithLocalFunctions`1/MyNestedClass`1/&lt;&gt;c__DisplayClass4_0`1/&lt;&lt;MyAsyncMethod&gt;g__MyAsyncLocalFunction|0&gt;d`1",
            true)]

        // Coverlet
        [InlineData(
            "Test.AsyncClass/<SendAsync>d__0",
            false,
            "Test.AsyncClass",
            "Test.AsyncClass",
            true)]
        [InlineData(
            "Test.ClassWithLocalFunctions`1/MyNestedClass`1",
            false,
            "Test.ClassWithLocalFunctions`1",
            "Test.ClassWithLocalFunctions`1",
            true)]
        [InlineData(
            "Test.ClassWithLocalFunctions`1/MyNestedClass`1/<>c__DisplayClass4_0`1/<<MyAsyncMethod>g__MyAsyncLocalFunction|0>d`1",
            false,
            "Test.ClassWithLocalFunctions`1",
            "Test.ClassWithLocalFunctions`1",
            true)]
        [InlineData(
            "Test.ClassWithLocalFunctions`1/MyNestedClass`1/<MyAsyncMethod>d__4`1",
            false,
            "Test.ClassWithLocalFunctions`1",
            "Test.ClassWithLocalFunctions`1",
            true)]
        [InlineData(
            "Test.GenericAsyncClass`1/<MyAsyncMethod>d__0",
            false,
            "Test.GenericAsyncClass`1",
            "Test.GenericAsyncClass`1",
            true)]
        [InlineData(
            "Test.GenericClass`2",
            false,
            "Test.GenericClass`2",
            "Test.GenericClass`2",
            true)]
        [InlineData(
            "Test.Program/EchoHandler",
            false,
            "Test.Program",
            "Test.Program",
            true)]
        [InlineData(
            "Test.Program/<CallAsyncMethod>d__1",
            false,
            "Test.Program",
            "Test.Program",
            true)]
        [InlineData(
            "Test.TestClass/NestedClass",
            false,
            "Test.TestClass",
            "Test.TestClass",
            true)]

        // DotNet coverage
        [InlineData(
            "Test.AsyncClass.<SendAsync>d__0",
            false,
            "Test.AsyncClass",
            "Test.AsyncClass",
            true)]
        [InlineData(
            "Test.GenericAsyncClass.<MyAsyncMethod>d__0<T>",
            false,
            "Test.GenericAsyncClass",
            "Test.GenericAsyncClass<T>",
            true)]
        [InlineData(
            "Test.Program.<CallAsyncMethod>d__1",
            false,
            "Test.Program",
            "Test.Program",
            true)]
        [InlineData(
            "Test.TestClass.<>c",
            false,
            "Test.TestClass",
            "Test.TestClass",
            true)]
        [InlineData(
            "Test.TestClass2.<>c__DisplayClass14_0",
            false,
            "Test.TestClass2",
            "Test.TestClass2",
            true)]
        [InlineData(
            "Test.ClassWithLocalFunctions.MyNestedClass.<MyAsyncMethod>d__4<T1, T2, T3>",
            false,
            "Test.ClassWithLocalFunctions.MyNestedClass",
            "Test.ClassWithLocalFunctions.MyNestedClass<T1, T2, T3>",
            true)]
        [InlineData(
            "Test.ClassWithLocalFunctions.MyNestedClass.<>c__DisplayClass4_0.<<MyAsyncMethod>g__MyAsyncLocalFunction|0>d<T1, T2, T3, T4>",
            false,
            "Test.ClassWithLocalFunctions.MyNestedClass",
            "Test.ClassWithLocalFunctions.MyNestedClass<T1, T2, T3, T4>",
            true)]
        [InlineData(
            "Test.AbstractGenericClass<TModel, TState>",
            false,
            "Test.AbstractGenericClass<TModel, TState>",
            "Test.AbstractGenericClass<TModel, TState>",
            true)]
        [InlineData(
            "Test.AnalyzerTestClass",
            false,
            "Test.AnalyzerTestClass",
            "Test.AnalyzerTestClass",
            true)]
        [InlineData(
            "Test.ClassWithExcludes",
            false,
            "Test.ClassWithExcludes",
            "Test.ClassWithExcludes",
            true)]
        [InlineData(
            "Test.ClassWithLocalFunctions.MyNestedClass<T1, T2>",
            false,
            "Test.ClassWithLocalFunctions.MyNestedClass<T1, T2>",
            "Test.ClassWithLocalFunctions.MyNestedClass<T1, T2>",
            true)]
        [InlineData(
            "Test.GenericClass<TModel, TState>",
            false,
            "Test.GenericClass<TModel, TState>",
            "Test.GenericClass<TModel, TState>",
            true)]
        [InlineData(
            "Test.Program",
            false,
            "Test.Program",
            "Test.Program",
            true)]
        [InlineData(
            "Test.Program.EchoHandler",
            false,
            "Test.Program.EchoHandler",
            "Test.Program.EchoHandler",
            true)]
        [InlineData(
            "Test.TestClass",
            false,
            "Test.TestClass",
            "Test.TestClass",
            true)]
        [InlineData(
            "Test.TestClass.NestedClass",
            false,
            "Test.TestClass.NestedClass",
            "Test.TestClass.NestedClass",
            true)]
        [InlineData(
            "Test.TestClass2",
            false,
            "Test.TestClass2",
            "Test.TestClass2",
            true)]
        public void ParseClassName(string rawName, bool rawMode, string expectedName,
            string expectedDisplayName, bool expectedInclude)
        {
            var result = CoberturaClassNameParser.ParseClassName(rawName, rawMode);

            Assert.Equal(expectedName, result.Name);
            Assert.Equal(expectedDisplayName, result.DisplayName);
            Assert.Equal(rawName, result.RawName);
            Assert.Equal(expectedInclude, result.Include);
        }

        [Theory]
        // RawMode
        [InlineData(
            new[] { "Fixture.Factory", "Fixture.Factory.<SendAsync>d__1<T>", "Fixture.Factory.Options" },
            true,
            new[] { "Fixture.Factory", "Fixture.Factory.<SendAsync>d__1<T>", "Fixture.Factory.Options" },
            new[] { "Fixture.Factory", "Fixture.Factory.<SendAsync>d__1<T>", "Fixture.Factory.Options" },
            new[] { "Fixture.Factory", "Fixture.Factory.<SendAsync>d__1<T>", "Fixture.Factory.Options" })]

        // Coverlet
        [InlineData(
            new[] { "Test.TestClass", "Test.TestClass/NestedClass", "Test.GenericAsyncClass`1/<MyAsyncMethod>d__0" },
            false,
            new[] { "Test.TestClass", "Test.TestClass", "Test.GenericAsyncClass`1" },
            new[] { "Test.TestClass", "Test.TestClass", "Test.GenericAsyncClass`1" },
            new[] { "Test.TestClass", "Test.TestClass/NestedClass", "Test.GenericAsyncClass`1/<MyAsyncMethod>d__0" })]

        // DotNet coverage: Generic methods of a class without generic types
        [InlineData(
            new[] { "Test.TestClass", "Test.TestClass.<>c", "Test.TestClass.<GenericAsyncMethod>d__4<T>" },
            false,
            new[] { "Test.TestClass", "Test.TestClass", "Test.TestClass" },
            new[] { "Test.TestClass", "Test.TestClass", "Test.TestClass" },
            new[] { "Test.TestClass", "Test.TestClass.<>c", "Test.TestClass" })]
        [InlineData(
            new[] { "Test.AutoMapperExtensions", "Test.AutoMapperExtensions.<>c__1<TResult>", "Test.AutoMapperExtensions.<>c__DisplayClass1_0<TResult>" },
            false,
            new[] { "Test.AutoMapperExtensions", "Test.AutoMapperExtensions", "Test.AutoMapperExtensions" },
            new[] { "Test.AutoMapperExtensions", "Test.AutoMapperExtensions", "Test.AutoMapperExtensions" },
            new[] { "Test.AutoMapperExtensions", "Test.AutoMapperExtensions", "Test.AutoMapperExtensions" })]
        [InlineData(
            new[] { "Fixture.Factory", "Fixture.Factory.<SendAsync>d__1<T>", "Fixture.Factory.<SendAsync>d__2<T, U>", "Fixture.Factory.<>c__2<T>", "Fixture.Factory.Options" },
            false,
            new[] { "Fixture.Factory", "Fixture.Factory", "Fixture.Factory", "Fixture.Factory", "Fixture.Factory.Options" },
            new[] { "Fixture.Factory", "Fixture.Factory", "Fixture.Factory", "Fixture.Factory", "Fixture.Factory.Options" },
            new[] { "Fixture.Factory", "Fixture.Factory", "Fixture.Factory", "Fixture.Factory", "Fixture.Factory.Options" })]

        // DotNet coverage: Generic methods of a generic class
        [InlineData(
            new[] { "Test.GenericAsyncClass<T>", "Test.GenericAsyncClass.<MyAsyncMethod>d__2<T>", "Test.GenericAsyncClass.<MyAsyncGenericMethod>d__3<T, T1>" },
            false,
            new[] { "Test.GenericAsyncClass<T>", "Test.GenericAsyncClass<T>", "Test.GenericAsyncClass<T>" },
            new[] { "Test.GenericAsyncClass<T>", "Test.GenericAsyncClass<T>", "Test.GenericAsyncClass<T>" },
            new[] { "Test.GenericAsyncClass<T>", "Test.GenericAsyncClass<T>", "Test.GenericAsyncClass<T>" })]
        [InlineData(
            new[] { "Test.GenericAsyncClass.<MyAsyncMethod>d__2<T>", "Test.GenericAsyncClass<T>" },
            false,
            new[] { "Test.GenericAsyncClass<T>", "Test.GenericAsyncClass<T>" },
            new[] { "Test.GenericAsyncClass<T>", "Test.GenericAsyncClass<T>" },
            new[] { "Test.GenericAsyncClass<T>", "Test.GenericAsyncClass<T>" })]
        [InlineData(
            new[] { "Test.GenericAsyncClass.InnerGenericClass<T, U>", "Test.GenericAsyncClass.InnerGenericClass.<MyNestedAsyncGenericMethod>d__2<T, U, U1>" },
            false,
            new[] { "Test.GenericAsyncClass.InnerGenericClass<T, U>", "Test.GenericAsyncClass.InnerGenericClass<T, U>" },
            new[] { "Test.GenericAsyncClass.InnerGenericClass<T, U>", "Test.GenericAsyncClass.InnerGenericClass<T, U>" },
            new[] { "Test.GenericAsyncClass.InnerGenericClass<T, U>", "Test.GenericAsyncClass.InnerGenericClass<T, U>" })]
        [InlineData(
            new[] { "Test.GenericAsyncClass.InnerNonGenericClass<T>", "Test.GenericAsyncClass.InnerNonGenericClass.<MyNestedAsyncGenericMethod>d__2<T, U1>" },
            false,
            new[] { "Test.GenericAsyncClass.InnerNonGenericClass<T>", "Test.GenericAsyncClass.InnerNonGenericClass<T>" },
            new[] { "Test.GenericAsyncClass.InnerNonGenericClass<T>", "Test.GenericAsyncClass.InnerNonGenericClass<T>" },
            new[] { "Test.GenericAsyncClass.InnerNonGenericClass<T>", "Test.GenericAsyncClass.InnerNonGenericClass<T>" })]
        [InlineData(
            new[] { "Test.ClassWithLocalFunctions.MyNestedClass<T1, T2>", "Test.ClassWithLocalFunctions.MyNestedClass.<MyAsyncMethod>d__4<T1, T2, T3>", "Test.ClassWithLocalFunctions.MyNestedClass.<>c__DisplayClass4_0.<<MyAsyncMethod>g__MyAsyncLocalFunction|0>d<T1, T2, T3, T4>" },
            false,
            new[] { "Test.ClassWithLocalFunctions.MyNestedClass<T1, T2>", "Test.ClassWithLocalFunctions.MyNestedClass<T1, T2>", "Test.ClassWithLocalFunctions.MyNestedClass<T1, T2>" },
            new[] { "Test.ClassWithLocalFunctions.MyNestedClass<T1, T2>", "Test.ClassWithLocalFunctions.MyNestedClass<T1, T2>", "Test.ClassWithLocalFunctions.MyNestedClass<T1, T2>" },
            new[] { "Test.ClassWithLocalFunctions.MyNestedClass<T1, T2>", "Test.ClassWithLocalFunctions.MyNestedClass<T1, T2>", "Test.ClassWithLocalFunctions.MyNestedClass<T1, T2>" })]

        // DotNet coverage: Generic types do not match the generic class
        [InlineData(
            new[] { "Fixture.Cache<TKey>", "Fixture.Cache.<GetAsync>d__0<T>" },
            false,
            new[] { "Fixture.Cache<TKey>", "Fixture.Cache" },
            new[] { "Fixture.Cache<TKey>", "Fixture.Cache<T>" },
            new[] { "Fixture.Cache<TKey>", "Fixture.Cache.<GetAsync>d__0<T>" })]

        // DotNet coverage: Class with and without generic types (the class with the most generic types is used)
        [InlineData(
            new[] { "Fixture.Result", "Fixture.Result<T>", "Fixture.Result.<MapAsync>d__1<T>", "Fixture.Result.<>c" },
            false,
            new[] { "Fixture.Result", "Fixture.Result<T>", "Fixture.Result<T>", "Fixture.Result" },
            new[] { "Fixture.Result", "Fixture.Result<T>", "Fixture.Result<T>", "Fixture.Result" },
            new[] { "Fixture.Result", "Fixture.Result<T>", "Fixture.Result<T>", "Fixture.Result.<>c" })]

        // DotNet coverage: Class without own class element (it gets the generic types which all compiler generated classes have in common)
        [InlineData(
            new[] { "Test.GenericAsyncClass.<MyAsyncMethod>d__0<T>" },
            false,
            new[] { "Test.GenericAsyncClass" },
            new[] { "Test.GenericAsyncClass<T>" },
            new[] { "Test.GenericAsyncClass.<MyAsyncMethod>d__0<T>" })]
        [InlineData(
            new[] { "Repro.Class1.<Method1>d__0", "Repro.Class1.<Method2>d__1<T>", "Repro.Class1.<Method3>d__2<T, TU>" },
            false,
            new[] { "Repro.Class1", "Repro.Class1", "Repro.Class1" },
            new[] { "Repro.Class1", "Repro.Class1", "Repro.Class1" },
            new[] { "Repro.Class1.<Method1>d__0", "Repro.Class1.<Method1>d__0", "Repro.Class1.<Method1>d__0" })]
        [InlineData(
            new[] { "Fixture.Extensions.<GetAsync>d__0<T>", "Fixture.Extensions.<PostAsync>d__1<TRequest, TResult>" },
            false,
            new[] { "Fixture.Extensions", "Fixture.Extensions" },
            new[] { "Fixture.Extensions", "Fixture.Extensions" },
            new[] { "Fixture.Extensions.<GetAsync>d__0<T>", "Fixture.Extensions.<GetAsync>d__0<T>" })]
        [InlineData(
            new[] { "Fixture.Service.<LoadAsync>d__0<T, TResult>", "Fixture.Service.<SaveAsync>d__1<T>" },
            false,
            new[] { "Fixture.Service", "Fixture.Service" },
            new[] { "Fixture.Service<T>", "Fixture.Service<T>" },
            new[] { "Fixture.Service.<SaveAsync>d__1<T>", "Fixture.Service.<SaveAsync>d__1<T>" })]
        [InlineData(
            new[] { "Fixture.Service.<LoadAsync>d__0<T, TResult>", "Fixture.Service.<QueryAsync>d__1<T, TOther>" },
            false,
            new[] { "Fixture.Service", "Fixture.Service" },
            new[] { "Fixture.Service<T>", "Fixture.Service<T>" },
            new[] { "Fixture.Service.<LoadAsync>d__0<T, TResult>", "Fixture.Service.<LoadAsync>d__0<T, TResult>" })]
        [InlineData(
            new[] { "Test.ClassWithLocalFunctions.MyNestedClass.<MyAsyncMethod>d__4<T1, T2, T3>", "Test.ClassWithLocalFunctions.MyNestedClass.<>c__DisplayClass4_0.<<MyAsyncMethod>g__MyAsyncLocalFunction|0>d<T1, T2, T3, T4>" },
            false,
            new[] { "Test.ClassWithLocalFunctions.MyNestedClass", "Test.ClassWithLocalFunctions.MyNestedClass" },
            new[] { "Test.ClassWithLocalFunctions.MyNestedClass<T1, T2, T3>", "Test.ClassWithLocalFunctions.MyNestedClass<T1, T2, T3>" },
            new[] { "Test.ClassWithLocalFunctions.MyNestedClass.<MyAsyncMethod>d__4<T1, T2, T3>", "Test.ClassWithLocalFunctions.MyNestedClass.<MyAsyncMethod>d__4<T1, T2, T3>" })]
        public void ParseClassNames(string[] rawNames, bool rawMode, string[] expectedNames,
            string[] expectedDisplayNames, string[] expectedRawNames)
        {
            var results = CoberturaClassNameParser.ParseClassNames(rawNames, rawMode);

            Assert.Equal(expectedNames, results.Select(r => r.Name));
            Assert.Equal(expectedDisplayNames, results.Select(r => r.DisplayName));
            Assert.Equal(expectedRawNames, results.Select(r => r.RawName));
        }
    }
}
