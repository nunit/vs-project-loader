// Keep the console runner, agents and recipe on tagged releases: for pre-releases,
// beta.N rather than dev builds.
#tool nuget:?package=NUnit.ConsoleRunner&version=4.0.0-beta.5

// Load the recipe
#load nuget:?package=NUnit.Cake.Recipe&version=2.0.0-beta.5
// Comment out above line and uncomment below for local tests of recipe changes
//#load ../NUnit.Cake.Recipe/recipe/*.cake

static readonly ExtensionSpecifier[] AGENTS = [
    new("NUnit.Extension.Net462PluggableAgent", "nunit-extension-net462-pluggable-agent", "4.1.3"),
    new("NUnit.Extension.Net80PluggableAgent", "nunit-extension-net80-pluggable-agent", "4.1.4") ];

static readonly IPackageTestRunner[] StandardRunners = [
    new NUnitConsoleRunner("NUnit.ConsoleRunner", "4.0.0-beta.5") { Dependencies = AGENTS } ];

// Initialize BuildSettings
BuildSettings.Initialize(
    Context,
    "Visual Studio Project Loader",
    "vs-project-loader",
    solutionFile: "vs-project-loader.sln",
    standardHeader: [
        "// ***********************************************************************",
        "// Copyright (c) Charlie Poole and contributors.",
        "// Licensed under the MIT License. See LICENSE.txt in root directory.",
        "// ***********************************************************************" ],
    unitTestRunner: new NUnitLiteRunner(),
    unitTests: "**/*.Tests.exe");

//////////////////////////////////////////////////////////////////////
// PACKAGE TESTS
//////////////////////////////////////////////////////////////////////

// test-lib targets net462 and net8.0, so each run loads both builds. The loader's
// default configuration is the first it finds (Debug), so the tests ask for Release.
static ExpectedResult TestLibResult() => new ExpectedResult("Passed") {
    Total = 8, Passed = 8, Failed = 0, Warnings = 0, Inconclusive = 0, Skipped = 0,
    Assemblies = [
        new ExpectedAssemblyResult("test-lib.dll", ".NETFramework,Version=v4.6.2"),
        new ExpectedAssemblyResult("test-lib.dll", ".NETCoreApp,Version=v8.0") ] };

var CsprojTest = new PackageTest(1, "CsprojTest")
{
    Description = "Run tests from a .csproj with two target frameworks",
    Arguments = "../../src/test-lib/test-lib.csproj --config=Release",
    ExpectedResult = TestLibResult()
};

var SolutionTest = new PackageTest(1, "SolutionTest")
{
    Description = "Run tests from a .sln containing that project",
    Arguments = "../../src/test-lib/test-lib.sln --config=Release",
    ExpectedResult = TestLibResult()
};

var ListExtensions = new PackageTest(1, "ListExtensions")
{
    Description = "List all extensions in case of failure",
    Arguments = "--list-extensions"
};

var AllTests = new PackageTest[] { CsprojTest, SolutionTest, ListExtensions };

//////////////////////////////////////////////////////////////////////
// NUGET PACKAGE
//////////////////////////////////////////////////////////////////////

BuildSettings.Packages.Add(
    new NuGetPackage(
        "NUnit.Extension.VSProjectLoader",
        source: "nuget/vs-project-loader.nuspec",
        checks: new PackageCheck[] {
            HasFiles("LICENSE.txt", "nunit_256.png"),
            HasDirectory("tools").WithFile("vs-project-loader.legacy.addins"),
            HasDirectory("tools/net462").WithFiles("vs-project-loader.dll", "nunit.engine.api.dll"),
            HasDirectory("tools/net8.0").WithFiles("vs-project-loader.dll", "nunit.engine.api.dll") },
        tests: AllTests,
        testRunners: StandardRunners
    ));

//////////////////////////////////////////////////////////////////////
// CHOCOLATEY PACKAGE
//////////////////////////////////////////////////////////////////////

BuildSettings.Packages.Add(
    new ChocolateyPackage(
        "nunit-extension-vs-project-loader",
        source: "choco/vs-project-loader.nuspec",
        checks: new PackageCheck[] {
            HasDirectory("tools").WithFiles("LICENSE.txt", "VERIFICATION.txt", "vs-project-loader.legacy.addins"),
            HasDirectory("tools/net462").WithFiles("vs-project-loader.dll", "nunit.engine.api.dll"),
            HasDirectory("tools/net8.0").WithFiles("vs-project-loader.dll", "nunit.engine.api.dll") },
        tests: AllTests,
        testRunners: StandardRunners
    ));

//////////////////////////////////////////////////////////////////////
// EXECUTION
//////////////////////////////////////////////////////////////////////

Build.Run();
