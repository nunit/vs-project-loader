// ***********************************************************************
// Copyright (c) Charlie Poole and contributors.
// Licensed under the MIT License. See LICENSE.txt in root directory.
// ***********************************************************************

using System;
using System.IO;
using System.Linq;
using NUnit.Engine.Extensibility;
using NUnit.Engine.Tests.resources;
using NUnit.Framework;

namespace NUnit.Engine.Services.ProjectLoaders.Tests
{
    [TestFixture]
    public class SdkProjectLoadTests : ProjectLoadTests
    {
        static ProjectData[] SdkProjects = new ProjectData[]
        {
            new ProjectData("sdk-net20-minimal.csproj")
                .RuntimeDirectory("net20"),
            new ProjectData("sdk-net20-minimal-with-target-frameworks.csproj")
                .RuntimeDirectory("net20"),
            new ProjectData("sdk-net20-with-assembly-name.csproj")
                .Named("the-assembly-name")
                .RuntimeDirectory("net20"),
            new ProjectData("sdk-net20-with-output-path.csproj")
                .RuntimeDirectory("net20"),
            new ProjectData("sdk-net20-with-output-path-no-target-framework.csproj")
                .WithConfig("Debug", "bin/output/sdk-net20-with-output-path-no-target-framework.dll")
                .WithConfig("Release", "bin/output/sdk-net20-with-output-path-no-target-framework.dll"),
            new ProjectData("sdk-net461-minimal-exe.csproj")
                .WithConfig("Debug", "bin/Debug/net461/sdk-net461-minimal-exe.exe")
                .WithConfig("Release", "bin/Release/net461/sdk-net461-minimal-exe.exe"),
            new ProjectData("sdk-net461-minimal-web.csproj")
                .WithConfig("Debug", "bin/Debug/net461/sdk-net461-minimal-web.exe")
                .WithConfig("Release", "bin/Release/net461/sdk-net461-minimal-web.exe"),
            new ProjectData("sdk-net461-with-assembly-name-dll.csproj")
                .Named("the-assembly-name")
                .RuntimeDirectory("net461"),
            new ProjectData("sdk-net461-with-assembly-name-exe.csproj")
                .WithConfig("Debug", "bin/Debug/net461/the-assembly-name.exe")
                .WithConfig("Release", "bin/Release/net461/the-assembly-name.exe"),
            new ProjectData("sdk-netcoreapp1.1-minimal.csproj")
                .RuntimeDirectory("netcoreapp1.1"),
            new ProjectData("sdk-netcoreapp1.1-with-assembly-name.csproj")
                .Named("the-assembly-name")
                .RuntimeDirectory("netcoreapp1.1"),
            new ProjectData("sdk-netcoreapp1.1-with-output-path.csproj")
                .WithConfig("Debug", "bin/Debug/netcoreapp1.1/sdk-netcoreapp1.1-with-output-path.dll")
                .WithConfig("Release", "bin/Release/special/netcoreapp1.1/sdk-netcoreapp1.1-with-output-path.dll"),
            new ProjectData("sdk-netcoreapp2.0-minimal-dll.csproj")
                .RuntimeDirectory("netcoreapp2.0"),
            new ProjectData("sdk-netcoreapp2.0-minimal-exe.csproj")
                .RuntimeDirectory("netcoreapp2.0"),
            new ProjectData("sdk-netcoreapp2.0-minimal-web.csproj")
                .RuntimeDirectory("netcoreapp2.0"),
            new ProjectData("sdk-netcoreapp2.1-with-assembly-name-exe.csproj")
                .Named("the-assembly-name")
                .RuntimeDirectory("netcoreapp2.1"),
            new ProjectData("sdk-netstandard2.0-minimal-dll.csproj")
                .RuntimeDirectory("netstandard2.0"),
            new ProjectData("sdk-netstandard2.0-minimal-exe.csproj")
                .RuntimeDirectory("netstandard2.0"),
            // On .NET 5 and later, an Exe or web project builds X.dll. The X.exe beside it
            // is a native apphost, which the engine can't load.
            new ProjectData("sdk-net5.0-minimal-exe.fsproj")
                .RuntimeDirectory("net5.0"),
            new ProjectData("sdk-net5.0-minimal-exe.vbproj")
                .RuntimeDirectory("net5.0"),
            new ProjectData("sdk-net8.0-minimal-web.csproj")
                .RuntimeDirectory("net8.0"),
            // The SDK may be named in an <Sdk> element or in <Import Sdk="..."> instead of
            // the Project element's Sdk attribute.
            new ProjectData("sdk-element-net8.0.csproj")
                .RuntimeDirectory("net8.0"),
            new ProjectData("sdk-import-net8.0.csproj")
                .RuntimeDirectory("net8.0"),
            new ProjectData("sdk-element-net462-web.csproj")
                .WithConfig("Debug", "bin/Debug/net462/sdk-element-net462-web.exe")
                .WithConfig("Release", "bin/Release/net462/sdk-element-net462-web.exe"),
            new ProjectData("sdk-multiple-frameworks.csproj")
                .WithConfig("Debug", "bin/Debug/net20/sdk-multiple-frameworks.dll", "bin/Debug/net45/sdk-multiple-frameworks.dll", "bin/Debug/net5.0/sdk-multiple-frameworks.dll")
                .WithConfig("Release", "bin/Release/net20/sdk-multiple-frameworks.dll", "bin/Release/net45/sdk-multiple-frameworks.dll", "bin/Release/net5.0/sdk-multiple-frameworks.dll")
        };

        [TestCaseSource(nameof(SdkProjects))]
        public void CanLoadSdkProject(ProjectData projectData)
        {
            CanLoadProject(projectData);
        }

        [Test]
        public void TargetFrameworksFromDirectoryBuildProps()
        {
            using (new TestResource("target-frameworks.props", NormalizePath(@"tfm-in-props\Directory.Build.props")))
            using (TestResource file = new TestResource("sdk-no-target-framework.csproj", NormalizePath(@"tfm-in-props\src\sdk-no-target-framework.csproj")))
            {
                IProject project = _loader.LoadFrom(file.Path);
                string projectDir = Path.GetDirectoryName(file.Path);

                Assert.That(project.ConfigNames, Is.EquivalentTo(new[] { "Debug", "Release" }));
                foreach (string config in project.ConfigNames)
                {
                    var subPackages = project.GetTestPackage(config).SubPackages;
                    Assert.That(subPackages.Select(p => p.FullName), Is.EqualTo(new[] {
                        Path.Combine(projectDir, NormalizePath($@"bin\{config}\net462\sdk-no-target-framework.dll")),
                        Path.Combine(projectDir, NormalizePath($@"bin\{config}\net8.0\sdk-no-target-framework.dll")) }));
                }
            }
        }

        [Test]
        public void NoTargetFrameworkAnywhere()
        {
            using (TestResource file = new TestResource("sdk-no-target-framework.csproj", NormalizePath(@"no-tfm\sdk-no-target-framework.csproj")))
            {
                var ex = Assert.Throws<ArgumentException>(() => _loader.LoadFrom(file.Path));
                Assert.That(ex.Message, Does.Contain("TargetFramework").And.Contain("sdk-no-target-framework.csproj"));
            }
        }
    }
}
