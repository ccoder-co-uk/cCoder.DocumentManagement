// ---------------------------------------------------------------
// Copyright (c) Paul.Ward@ccoder.co.uk
// ---------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;

using Microsoft.Win32.SafeHandles;

namespace cCoder.DocumentManagement.Dependencies;

internal sealed class SmbShareEnumerationDependency : SafeHandleZeroOrMinusOneIsInvalid
{
    private const int MoreData = 234;

    private SmbShareEnumerationDependency(IntPtr buffer)
        : base(ownsHandle: true)
    {
        SetHandle(handle: buffer);
    }

    internal static IEnumerable<string> Enumerate(string server)
    {
        uint resumeHandle = 0;
        int result;

        do
        {
            result = NetShareEnum(
                serverName: server,
                level: 1,
                buffer: out IntPtr buffer,
                preferredMaximumLength: 16384,
                entriesRead: out uint entriesRead,
                totalEntries: out _,
                resumeHandle: ref resumeHandle);

            using SmbShareEnumerationDependency page = new(buffer: buffer);

            if (result != 0 && result != MoreData)
            {
                throw new Win32Exception(error: result);
            }

            int entrySize = IntPtr.Size * 3;

            for (int index = 0; index < entriesRead; index++)
            {
                IntPtr entry = IntPtr.Add(pointer: page.handle, offset: index * entrySize);
                int type = Marshal.ReadInt32(ptr: entry, ofs: IntPtr.Size);
                string name = Marshal.PtrToStringUni(ptr: Marshal.ReadIntPtr(ptr: entry));

                if (type == 0 && !string.IsNullOrEmpty(value: name) &&
                    !name.EndsWith(value: '$'))
                {
                    yield return server + "\\" + name;
                }
            }
        }
        while (result == MoreData);
    }

    protected override bool ReleaseHandle() =>
        NetApiBufferFree(buffer: handle) == 0;

    [DllImport("Netapi32.dll", CharSet = CharSet.Unicode)]
    private static extern int NetShareEnum(
        string serverName,
        uint level,
        out IntPtr buffer,
        uint preferredMaximumLength,
        out uint entriesRead,
        out uint totalEntries,
        ref uint resumeHandle);

    [DllImport("Netapi32.dll")]
    private static extern int NetApiBufferFree(IntPtr buffer);
}