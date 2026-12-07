// ***********************************************************************
// Copyright (c) Charlie Poole and contributors.
// Licensed under the MIT License. See LICENSE.txt in root directory.
// ***********************************************************************

using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Xml;

/// <summary>
/// Load a project in the SDK project format.
/// </summary>
namespace NUnit.Engine.Services.ProjectLoaders
{
    public static class SdkProjectHelper
    {
        // .NET Framework TFMs have no dot (net20, net462, net48). Those of .NET 5 and
        // later do (net5.0, net8.0-windows), and must not match.
        private static readonly Regex netFramework = new Regex(@"^net\d+$");

        // Gets TargetFrameworks, or failing that TargetFramework, from a project or props
        // file. Conditions are ignored. Directory.Build.props has no namespace in current
        // SDKs, but older ones may use the MSBuild namespace, so we match on local names.
        private static string GetTargetFrameworks(XmlDocument doc)
        {
            const string GROUP = "/*[local-name()='Project']/*[local-name()='PropertyGroup']";
            return doc.SelectSingleNode($"{GROUP}/*[local-name()='TargetFrameworks']")?.InnerText ??
                doc.SelectSingleNode($"{GROUP}/*[local-name()='TargetFramework']")?.InnerText;
        }

        // MSBuild imports the nearest Directory.Build.props in the project's directory or
        // any directory above it. We read only that file: imports it makes are not followed.
        private static string GetTargetFrameworksFromDirectoryBuildProps(string projectDir)
        {
            for (var dir = new DirectoryInfo(projectDir); dir != null; dir = dir.Parent)
            {
                string propsPath = Path.Combine(dir.FullName, "Directory.Build.props");
                if (File.Exists(propsPath))
                {
                    var props = new XmlDocument();
                    props.Load(propsPath);
                    return GetTargetFrameworks(props);
                }
            }

            return null;
        }

        /// <summary>
        /// Gets the name of the SDK a project uses, or null if it isn't an SDK project.
        /// The SDK may be named in the Project element's Sdk attribute, in an Sdk element,
        /// or in the Sdk attribute of an Import element.
        /// </summary>
        public static string GetSdkName(XmlDocument doc)
        {
            return doc.SelectSingleNode("/Project/@Sdk")?.Value ??
                doc.SelectSingleNode("/Project/Sdk/@Name")?.Value ??
                doc.SelectSingleNode("/Project/Import/@Sdk")?.Value;
        }

        public static void LoadSdkProject(this VSProject project, XmlDocument doc)
        {
            XmlNode root = doc.SelectSingleNode("Project");
            string sdk = GetSdkName(doc);
            if (root == null || sdk == null)
                throw new InvalidOperationException("Invalid format for Sdk project");

            var targetFrameworksText = GetTargetFrameworks(doc) ?? GetTargetFrameworksFromDirectoryBuildProps(project.ProjectDir);
            if (targetFrameworksText == null)
                throw new ArgumentException(
                    $"No TargetFramework or TargetFrameworks found in {Path.GetFileName(project.ProjectPath)} or in a Directory.Build.props file above it");
            string[] targetFrameworks = targetFrameworksText.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);

            XmlNode assemblyNameNode = doc.SelectSingleNode("Project/PropertyGroup/AssemblyName");
            string commonOutputPath = null;
            var appendTargetFrameworkNode = doc.SelectSingleNode("Project/PropertyGroup/AppendTargetFrameworkToOutputPath");
            bool appendTargetFramework = appendTargetFrameworkNode == null || appendTargetFrameworkNode.InnerText.ToLower() == "true";

            foreach (string targetFramework in targetFrameworks)
            {
                // Even console apps are dll's even if <OutputType> has value 'EXE',
                // if TargetFramework is netcore
                string outputType = "dll";

                if (netFramework.IsMatch(targetFramework))
                {
                    // When targetting standard .Net framework, the default is still dll,
                    // however, OutputType is now honoured.
                    // Also if Sdk = 'Microsoft.NET.Sdk.Web' then OutputType default is exe

                    if (sdk == "Microsoft.NET.Sdk.Web")
                    {
                        outputType = "exe";
                    }
                    else
                    {
                        XmlNode outputTypeNode = doc.SelectSingleNode("Project/PropertyGroup/OutputType");
                        if (outputTypeNode != null && outputTypeNode.InnerText != "Library")
                        {
                            outputType = "exe";
                        }
                    }
                }

                string assemblyName = assemblyNameNode == null
                    ? $"{project.Name}.{outputType}"
                    : $"{assemblyNameNode.InnerText}.{outputType}";

                XmlNodeList propertyGroups = doc.SelectNodes("/Project/PropertyGroup");

                foreach (XmlElement propertyGroup in propertyGroups)
                {
                    string configName = propertyGroup.GetConfigNameFromCondition();

                    XmlElement outputPathElement = (XmlElement)propertyGroup.SelectSingleNode("OutputPath");
                    string outputPath = outputPathElement?.InnerText;

                    if (outputPath == null)
                        continue;

                    if (configName == null)
                    {
                        commonOutputPath = outputPath;
                        continue;
                    }

                    if (appendTargetFramework)
                    {
                        var suffix = "/" + targetFramework;
                        if (!outputPath.EndsWith(suffix))
                            outputPath += suffix;
                    }

                    project.AddConfig(configName, Path.Combine(outputPath, assemblyName));
                }
            }

            // TODO: Verify this... What is the expected behavior with and without a Configurtions element?

            // By convention there is a Debug and a Release configuration unless others are explicitly 
            // mentioned in the project file. If we have less than 2 then at least one of those is missing.
            // We cannot tell however if the existing configuration is meant to replace Debug or Release.
            // Therefore we just add what is missing. The one that has been replaced will not be used.
            if (project.ConfigNames.Count < 2)
            {
                foreach (string configName in new[] { "Debug", "Release" })
                {
                    if (!project.ConfigNames.Contains(configName))
                    {
                        foreach (string targetFramework in targetFrameworks)
                        {
                            // TODO: Duplicate code to be consolidated
                            // Even console apps are dll's even if <OutputType> has value 'EXE',
                            // if TargetFramework is netcore
                            string outputType = "dll";

                            if (netFramework.IsMatch(targetFramework))
                            {
                                // When targetting standard .Net framework, the default is still dll,
                                // however, OutputType is now honoured.
                                // Also if Sdk = 'Microsoft.NET.Sdk.Web' then OutputType default is exe
            
                                if (sdk == "Microsoft.NET.Sdk.Web")
                                {
                                    outputType = "exe";
                                }
                                else
                                {
                                    XmlNode outputTypeNode = doc.SelectSingleNode("Project/PropertyGroup/OutputType");
                                    if (outputTypeNode != null && outputTypeNode.InnerText != "Library")
                                    {
                                        outputType = "exe";
                                    }
                                }
                            }

                            string assemblyName = assemblyNameNode == null
                                ? $"{project.Name}.{outputType}"
                                : $"{assemblyNameNode.InnerText}.{outputType}";

                            string outputPath = commonOutputPath != null
                                ? commonOutputPath.Replace("$(Configuration)", configName)
                                : $@"bin\{configName}";
                            if (appendTargetFramework)
                                outputPath += "/" + targetFramework;
                            project.AddConfig(configName, Path.Combine(outputPath, assemblyName));
                        }
                    }
                }
            }
        }
    }
}
