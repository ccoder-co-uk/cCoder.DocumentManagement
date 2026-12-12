// ---------------------------------------------------------------
// Copyright (c) Paul.Ward@ccoder.co.uk
// ---------------------------------------------------------------

using System;
using System.Collections.Generic;

using cCoder.CodeAnalysis.Exposures;
using cCoder.DocumentManagement.Dependencies;

namespace cCoder.DocumentManagement.Brokers;

internal interface ISmbShareBroker
{
    bool IsServerRoot(string path);
    IEnumerable<string> EnumerateShares(string path);
}

internal sealed class SmbShareBroker : ISmbShareBroker, IUtilityBroker
{
    public bool IsServerRoot(string path)
    {
        string server = path.TrimEnd(trimChar: '\\');

        return server.StartsWith(value: @"\\", comparisonType: StringComparison.Ordinal)
            && server.Length > 2
            && server.AsSpan(start: 2)
                .IndexOfAny(value0: '\\', value1: '/', value2: ':') < 0
            && Uri.CheckHostName(name: server[2..]) is UriHostNameType.Dns or UriHostNameType.IPv4;
    }

    public IEnumerable<string> EnumerateShares(string path) =>
        SmbShareEnumerationDependency.Enumerate(server: path.TrimEnd(trimChar: '\\'));
}