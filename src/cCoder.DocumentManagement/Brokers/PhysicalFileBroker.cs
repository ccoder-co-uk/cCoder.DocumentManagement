// ---------------------------------------------------------------
// Copyright (c) Paul.Ward@ccoder.co.uk
// ---------------------------------------------------------------

using System.Collections.Generic;
using System.IO;
using System.Linq;

using cCoder.CodeAnalysis.Exposures;
using cCoder.DocumentManagement.Dependencies;

namespace cCoder.DocumentManagement.Brokers;

internal interface IPhysicalFileBroker
{
    string GetFullPath(string path);
    string CombinePath(string directory, string name);
    FileAttributes GetAttributes(string path);
    Stream OpenRead(string path);
    IEnumerable<string> EnumerateFileNames(string path);
}

internal sealed class PhysicalFileBroker : IPhysicalFileBroker, IUtilityBroker
{
    public string GetFullPath(string path) =>
        Path.GetFullPath(path: path);

    public string CombinePath(string directory, string name) =>
        Path.Combine(path1: directory, path2: name);

    public FileAttributes GetAttributes(string path) =>
        File.GetAttributes(path: path);

    public Stream OpenRead(string path) =>
        new PhysicalFileStreamDependency(path: path);

    public IEnumerable<string> EnumerateFileNames(string path) =>
        Directory.EnumerateFiles(
            path: path,
            searchPattern: "*",
            enumerationOptions: new EnumerationOptions { AttributesToSkip = FileAttributes.ReparsePoint })
            .Select(selector: file => Path.GetFileName(path: file));
}