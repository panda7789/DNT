using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using Dnt.Commands.Infrastructure;
using NConsole;

namespace Dnt.Commands.Packages.Switcher
{
    public class TargetsFileHelper
    {
        private readonly string _targetsFilePath;
        private readonly IConsoleHost _host;

        public TargetsFileHelper(string targetsFilePath, IConsoleHost host)
        {
            _targetsFilePath = targetsFilePath;
            _host = host;
        }

        public bool FileExists => !string.IsNullOrEmpty(_targetsFilePath) && File.Exists(_targetsFilePath);

        /// <summary>
        /// Switches PackageReference to ProjectReference in the targets file
        /// </summary>
        public IReadOnlyDictionary<string, string> SwitchPackageToProject(
            string packageName, List<string> projectPaths, string projectDirectory)
        {
            var switchedPackages = new Dictionary<string, string>();

            if (!FileExists)
                return switchedPackages;

            try
            {
                var document = XDocument.Load(_targetsFilePath);
                var ns = document.Root?.Name.NamespaceName;
                var xns = string.IsNullOrEmpty(ns) ? XNamespace.None : XNamespace.Get(ns);

                var packageReferences = document.Descendants(xns + "PackageReference")
                    .Where(x => (string)x.Attribute("Include") == packageName)
                    .ToList();

                foreach (var packageRef in packageReferences)
                {
                    var version = (string)packageRef.Attribute("Version");
                    switchedPackages[packageName] = version;

                    // Get the parent ItemGroup
                    var itemGroup = packageRef.Parent;
                    if (itemGroup != null)
                    {
                        // Remove the PackageReference
                        packageRef.Remove();

                        // Add ProjectReference elements for each project path
                        foreach (var projectPath in projectPaths)
                        {
                            var relativePath = PathUtilities.ToRelativePath(projectPath, projectDirectory);
                            var projectRef = new XElement(xns + "ProjectReference",
                                new XAttribute("Include", relativePath));
                            itemGroup.Add(projectRef);
                        }
                    }
                }

                if (packageReferences.Any())
                {
                    SaveWithLineEndings(document);
                    _host.WriteMessage($"Switched package '{packageName}' to project references in targets file\n");
                }
            }
            catch (Exception ex)
            {
                _host.WriteError($"Error processing targets file '{_targetsFilePath}': {ex.Message}\n");
            }

            return switchedPackages;
        }

        /// <summary>
        /// Switches ProjectReference to PackageReference in the targets file
        /// </summary>
        public IReadOnlyList<(string ProjectPath, string PackageVersion)> SwitchProjectToPackage(
            string packageName, string packageVersion, List<string> projectPaths, string projectDirectory)
        {
            var switchedProjects = new List<(string ProjectPath, string PackageVersion)>();

            if (!FileExists)
                return switchedProjects;

            try
            {
                var document = XDocument.Load(_targetsFilePath);
                var ns = document.Root?.Name.NamespaceName;
                var xns = string.IsNullOrEmpty(ns) ? XNamespace.None : XNamespace.Get(ns);

                var absoluteProjectPaths = projectPaths
                    .Select(p => PathUtilities.ToAbsolutePath(p, projectDirectory))
                    .ToList();

                var projectReferences = document.Descendants(xns + "ProjectReference")
                    .Where(x =>
                    {
                        var include = (string)x.Attribute("Include");
                        var absolutePath = PathUtilities.ToAbsolutePath(include, Path.GetDirectoryName(_targetsFilePath));
                        return absoluteProjectPaths.Contains(absolutePath);
                    })
                    .ToList();

                foreach (var projectRef in projectReferences)
                {
                    switchedProjects.Add((_targetsFilePath, packageVersion));

                    // Get the parent ItemGroup
                    var itemGroup = projectRef.Parent;
                    if (itemGroup != null)
                    {
                        // Remove the ProjectReference
                        projectRef.Remove();

                        // Add PackageReference element
                        var packageRef = new XElement(xns + "PackageReference",
                            new XAttribute("Include", packageName),
                            new XAttribute("Version", packageVersion));
                        itemGroup.Add(packageRef);
                    }
                }

                if (projectReferences.Any())
                {
                    SaveWithLineEndings(document);
                    _host.WriteMessage($"Switched project references to package '{packageName}' in targets file\n");
                }
            }
            catch (Exception ex)
            {
                _host.WriteError($"Error processing targets file '{_targetsFilePath}': {ex.Message}\n");
            }

            return switchedProjects;
        }

        private void SaveWithLineEndings(XDocument document)
        {
            var fileContent = File.ReadAllText(_targetsFilePath);
            var lineEndings = fileContent.Contains("\r\n") ? "\r\n" : "\n";

            // Save with declaration if it exists
            var settings = new XmlWriterSettings
            {
                OmitXmlDeclaration = false,
                Indent = true,
                IndentChars = "  "
            };

            using (var writer = XmlWriter.Create(_targetsFilePath, settings))
            {
                document.Save(writer);
            }

            // Restore original line endings if needed
            if (lineEndings != Environment.NewLine)
            {
                var content = File.ReadAllText(_targetsFilePath);
                File.WriteAllText(_targetsFilePath, content.Replace(Environment.NewLine, lineEndings));
            }
        }
    }
}
