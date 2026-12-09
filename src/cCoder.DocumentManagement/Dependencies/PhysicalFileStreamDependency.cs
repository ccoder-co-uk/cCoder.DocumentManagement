// ---------------------------------------------------------------
// Copyright (c) Paul.Ward@ccoder.co.uk
// ---------------------------------------------------------------

using System.IO;

namespace cCoder.DocumentManagement.Dependencies;

internal sealed class PhysicalFileStreamDependency(string path)
    : FileStream(path: path, mode: FileMode.Open, access: FileAccess.Read, share: FileShare.Read)
{
    protected override void Dispose(bool disposing) =>
        base.Dispose(disposing: disposing);
}