// ---------------------------------------------------------------
// Copyright (c) Paul.Ward@ccoder.co.uk
// ---------------------------------------------------------------

using System;
using cCoder.Eventing.Models;

namespace cCoder.DocumentManagement.Models;

public class DocumentManagementConfiguration
{
    public int? SslPort { get; set; }
    public string RootPath { get; set; }
    public EventProvider[] EventProviders { get; set; }
    public Guid[] FolderIndexingMounts { get; set; }
    public string[] FolderIndexingAllowedPaths { get; set; }
    public string SmbCredentialPath { get; set; }
    public string SmbCredentialUserName { get; set; }
    public string SmbCredentialDomain { get; set; }
    public int? FolderIndexingBatchSize { get; set; }
    public TimeSpan? FolderIndexingBatchDelay { get; set; }
    public TimeSpan? FolderIndexingInterval { get; set; }

}