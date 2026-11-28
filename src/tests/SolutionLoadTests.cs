// ***********************************************************************
// Copyright (c) Charlie Poole and contributors.
// Licensed under the MIT License. See LICENSE.txt in root directory.
// ***********************************************************************

using System.IO;
using NUnit.Engine.Extensibility;
using NUnit.Engine.Tests.resources;
using NUnit.Framework;

namespace NUnit.Engine.Services.ProjectLoaders.Tests
{
    [TestFixture]
    public class SolutionLoadTests : ProjectLoadTests
    {
        [Test]
        public void VS2003Solution()
        {
            using (new TestResource("legacy-sample.csproj", NormalizePath(@"csharp\legacy-sample.csproj")))
            using (new TestResource("legacy-sample.vjsproj", NormalizePath(@"jsharp\legacy-sample.vjsproj")))
            using (new TestResource("legacy-sample.vbproj", NormalizePath(@"vb\legacy-sample.vbproj")))
            using (new TestResource("legacy-sample.vcproj", NormalizePath(@"cpp-sample\legacy-sample.vcproj")))
            using (TestResource file = new TestResource("legacy-samples.sln"))
            {
                IProject project = _loader.LoadFrom(file.Path);

                PerformStandardChecks(project, 4, 4);
            }
        }

        [Test]
        public void VS2005Solution()
        {
            using (new TestResource("nonsdk-sample.csproj", NormalizePath(@"csharp\nonsdk-sample.csproj")))
            using (new TestResource("nonsdk-sample.vjsproj", NormalizePath(@"jsharp\nonsdk-sample.vjsproj")))
            using (new TestResource("nonsdk-sample.vbproj", NormalizePath(@"vb\nonsdk-sample.vbproj")))
            using (new TestResource("legacy-sample.vcproj", NormalizePath(@"cpp-sample\legacy-sample.vcproj")))
            using (TestResource file = new TestResource("solution-vs2005-samples.sln"))
            {
                IProject project = _loader.LoadFrom(file.Path);

                PerformStandardChecks(project, 4, 4);
            }
        }

        [Test]
        public void SolutionWithMultiplePlatforms()
        {
            using (new TestResource("nonsdk-multiple-platforms.csproj"))
            using (TestResource file = new TestResource("solution-with-multiple-platforms.sln"))
            {
                IProject project = _loader.LoadFrom(file.Path);
                PerformStandardChecks(project, 3, 3);

                string tempDir = Path.GetDirectoryName(file.Path);
                foreach (string config in project.ConfigNames)
                {
                    var subPackages = project.GetTestPackage(config).SubPackages;
                    Assert.That(subPackages[0].FullName, Is.EqualTo(
                        $"{tempDir}\\bin\\{config}\\MultiplePlatformProject.dll"));
                    Assert.That(subPackages[1].FullName, Is.EqualTo(
                        $"{tempDir}\\bin\\x64\\{config}\\MultiplePlatformProject.dll"));
                    Assert.That(subPackages[2].FullName, Is.EqualTo(
                        $"{tempDir}\\bin\\x86\\{config}\\MultiplePlatformProject.dll"));
                }
            }
        }

        [Test]
        public void SolutionWithWebApplication()
        {
            using (new TestResource("legacy-sample.csproj", NormalizePath(@"legacy-sample\legacy-sample.csproj")))
            using (TestResource file = new TestResource("solution-with-web-application.sln"))
            {
                IProject project = _loader.LoadFrom(file.Path);
                // Web project is ignored
                PerformStandardChecks(project, 1, 1);
            }
        }

        [Test]
        public void SolutionWithUnmanagedCpp()
        {
            using (new TestResource("legacy-sample.csproj", NormalizePath(@"legacy-sample\legacy-sample.csproj")))
            using (new TestResource("legacy-unmanaged.vcproj", NormalizePath(@"legacy-unmanaged\legacy-unmanaged.vcproj")))
            using (TestResource file = new TestResource("solution-with-unmanaged-cpp.sln"))
            {
                IProject project = _loader.LoadFrom(file.Path);

                PerformStandardChecks(project, 2, 2);
            }
        }

        [Test]
        public void SolutionWithDisabledProject()
        {
            using (new TestResource("nonsdk-sample.csproj", NormalizePath(@"csharp-sample\nonsdk-sample.csproj")))
            using (new TestResource("nonsdk-debug-only.csproj", NormalizePath(@"csharp-debug-only\nonsdk-debug-only.csproj")))
            using (TestResource file = new TestResource("solution-with-disabled-project.sln"))
            {
                IProject project = _loader.LoadFrom(file.Path);
                PerformStandardChecks(project, 1, 2);
            }
        }

        [Test]
        public void SolutionWithNonNunitTestProject()
        {
            using (new TestResource("nonsdk-sample.csproj", NormalizePath(@"csharp-sample\nonsdk-sample.csproj")))
            using (new TestResource("nonsdk-debug-only-no-nunit.csproj", NormalizePath(@"debug-only-no-nunit\nonsdk-debug-only-no-nunit.csproj")))
            using (TestResource file = new TestResource("solution-with-non-nunit-project.sln"))
            {
                IProject project = _loader.LoadFrom(file.Path);
                PerformStandardChecks(project, 2, 2);
            }
        }

        [Test]
        public void SolutionWithProjectUsingPackageReference()
        {
            using (new TestResource("nonsdk-package-reference.csproj", NormalizePath(@"project-with-package-reference\nonsdk-package-reference.csproj")))
            using (TestResource file = new TestResource("solution-with-package-reference.sln"))
            {
                IProject project = _loader.LoadFrom(file.Path);
                PerformStandardChecks(project, 1, 1);
            }
        }

        [Test]
        public void SolutionWithMultipleRuntimes()
        {
            using (new TestResource("sdk-multiple-frameworks.csproj", NormalizePath("sdk-multiple-frameworks.csproj")))
            using (TestResource file = new TestResource("solution-multiple-frameworks.sln"))
            {
                IProject project = _loader.LoadFrom(file.Path);
                PerformStandardChecks(project, 3, 3);
            }
        }

        [Test]
        public void SecondSolutionDoesNotInheritAssembliesOfFirst()
        {
            // The engine keeps one loader for the whole process, so a runner that loads
            // several solutions uses the same loader instance for all of them.
            using (new TestResource("legacy-sample.csproj", NormalizePath(@"csharp\legacy-sample.csproj")))
            using (new TestResource("legacy-sample.vjsproj", NormalizePath(@"jsharp\legacy-sample.vjsproj")))
            using (new TestResource("legacy-sample.vbproj", NormalizePath(@"vb\legacy-sample.vbproj")))
            using (new TestResource("legacy-sample.vcproj", NormalizePath(@"cpp-sample\legacy-sample.vcproj")))
            using (TestResource file = new TestResource("legacy-samples.sln"))
            {
                _loader.LoadFrom(file.Path);
            }

            using (new TestResource("nonsdk-package-reference.csproj", NormalizePath(@"project-with-package-reference\nonsdk-package-reference.csproj")))
            using (TestResource file = new TestResource("solution-with-package-reference.sln"))
            {
                IProject project = _loader.LoadFrom(file.Path);
                PerformStandardChecks(project, 1, 1);
            }
        }

        private void PerformStandardChecks(IProject project, int dbgCount, int relCount)
        {
            Assert.That(project.ConfigNames, Is.EqualTo(new object[] { "Debug", "Release" }));

            var package = project.GetTestPackage("Debug");
            Assert.That(package.SubPackages.Count,
                Is.EqualTo(dbgCount), $"Debug should have {dbgCount} assemblies");
            Assert.That(package.Settings.HasSetting("SkipNonTestAssemblies"));

            package = project.GetTestPackage("Release");
            Assert.That(package.SubPackages.Count,
                Is.EqualTo(relCount), $"Release should have {relCount} assemblies");
            Assert.That(package.Settings.HasSetting("SkipNonTestAssemblies"));
        }
    }
}
