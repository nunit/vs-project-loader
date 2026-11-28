# vs-project-loader

NUnit engine extension that enables loading of VS projects and solutions.

With the extension installed, you can give the console a Visual Studio solution or project in place of test assemblies:

```
nunit4-console MySolution.sln --config=Release
```

The extension reads the file, works out which assemblies the build produces, and passes them to the engine. It doesn't build anything, so build the solution first.

Version 4 of the extension works with version 4 of the NUnit engine. With version 3 of the console and engine, use version 3.9.

## Supported files

- Solutions: `.sln`
- Projects: `.csproj`, `.vbproj`, `.fsproj`, `.vjsproj` and `.vcproj`

Projects may be in any of three formats:

- SDK-style projects (`<Project Sdk="...">`)
- Non-SDK projects, as used by Visual Studio 2005 to 2017
- Visual Studio 2002 and 2003 projects (`<VisualStudioProject>`), including Visual C++ `.vcproj` files

## Choosing a configuration

Unless you give one with `--config`, the extension uses the first configuration it finds in the file. That is usually `Debug`. To test a release build, use `--config=Release`.

## Known limitations

The extension reads project files as XML. It doesn't evaluate them the way MSBuild does, so it only sees what is written in the project file itself. In particular:

- **`Directory.Build.props` and other imported files are ignored.** If `TargetFramework` or `TargetFrameworks` is set only in an imported file, the project can't be loaded, and neither can a solution containing it. An `OutputPath` or `BaseOutputPath` set in an imported file is ignored, so the extension looks for the assemblies in the default location ([#67](https://github.com/nunit/vs-project-loader/issues/67)).
- **The artifacts output layout (`UseArtifactsOutput`) isn't supported.** The extension looks for assemblies under `bin`.
- **Properties are expanded only for `$(Configuration)`.** For example, an `AssemblyName` of `$(MSBuildProjectName).Tests` is not expanded.
- **`RuntimeIdentifier` is ignored.** Output in a runtime-specific folder such as `bin\Release\net8.0\win-x64\` isn't found.
- **Platforms are only partly supported.**
  - In a project, the platform part of a condition such as `'Debug|x64'` is ignored, so the output paths for every platform are included in that configuration.
  - In a solution, configurations that differ only by platform are merged, so `Debug|Any CPU` and `Debug|x64` both become `Debug`.
- **Configurations come only from conditional property groups that set `OutputPath`.** The `<Configurations>` property is ignored. In an SDK project, if fewer than two configurations are found, `Debug` and `Release` are assumed.
- **An SDK project must name its SDK in the `Sdk` attribute.** A project that uses an `<Sdk Name="..."/>` element or `<Import Sdk="..."/>` instead is read as having no configurations, and is silently left out of any solution that contains it.
- **Some file types aren't recognized:** `.slnx` and `.slnf` solutions, and `.vcxproj` projects.

The extension doesn't check that the assemblies it reports exist. When one is in a place it doesn't expect, the engine reports the file it was given as not found.

Most of these limitations would go away if the extension used MSBuild to evaluate projects. That's planned for a later version ([#25](https://github.com/nunit/vs-project-loader/issues/25), [#65](https://github.com/nunit/vs-project-loader/issues/65)).
