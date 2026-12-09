// ---------------------------------------------------------------
// Copyright (c) Paul.Ward@ccoder.co.uk
// ---------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;

using Microsoft.Win32.SafeHandles;

namespace cCoder.DocumentManagement.Dependencies;

internal sealed class SmbNetworkIdentityDependency : IDisposable
{
    private readonly SafeAccessTokenHandle token;

    internal SmbNetworkIdentityDependency(string credentialPath, string userName, string domain)
    {
        if (string.IsNullOrWhiteSpace(value: credentialPath))
        {
            return;
        }

        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException(message: "SMB network credentials require Windows.");
        }

        byte[] secret = ProtectedData.Unprotect(
            encryptedData: File.ReadAllBytes(path: credentialPath),
            optionalEntropy: null,
            scope: DataProtectionScope.LocalMachine);

        try
        {
            if (!LogonUser(
                    userName: userName,
                    domain: domain,
                    password: Encoding.Unicode.GetString(bytes: secret),
                    logonType: 9,
                    provider: 3,
                    token: out token))
            {
                throw new Win32Exception(error: Marshal.GetLastWin32Error());
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(buffer: secret);
        }
    }

    internal TResult Run<TResult>(Func<TResult> operation) =>
        token is not null && OperatingSystem.IsWindows()
            ? WindowsIdentity.RunImpersonated(safeAccessTokenHandle: token, func: operation)
            : operation();

    internal IEnumerable<string> Enumerate(Func<IEnumerable<string>> operation)
    {
        using IEnumerator<string> iterator = Run(
            operation: () => operation()
                .GetEnumerator());

        while (Run(operation: iterator.MoveNext))
        {
            yield return iterator.Current;
        }
    }

    public void Dispose() =>
        token?.Dispose();

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool LogonUser(
        string userName,
        string domain,
        string password,
        int logonType,
        int provider,
        out SafeAccessTokenHandle token);
}