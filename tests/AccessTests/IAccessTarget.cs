namespace AP.Contracts.AccessTests;

/// <summary>
/// The system under test, seen from outside. Every call must reach the server side
/// (CLAUDE.md rule 2: client-side checks do not count).
/// </summary>
public interface IAccessTarget
{
    string Name { get; }
    /// <summary>True only for a real Dataverse/SharePoint environment. Simulator results never count as approval.</summary>
    bool IsRealEnvironment { get; }

    Task<SeedData> SeedAsync();

    ISession As(Actor actor);
    ISession Anonymous();
    ISession ExpiredSession();
    string UpnOf(Actor actor);

    /// <summary>Deepest read level per security role on Contract and its child tables, read from the role definitions.</summary>
    Task<IReadOnlyDictionary<string, string>> GetRoleReadDepthsAsync();
    string AdministratorRoleName { get; }

    /// <summary>Changes level as Contract administrator and waits until rows and files have been moved.</summary>
    Task ChangeLevelAsync(Guid contractId, Level newLevel);

    /// <summary>Puts a file belonging to the contract in a library that does not match the contract's level.</summary>
    Task<FileRef> PlaceFileInWrongLibraryAsync(Guid contractId);
    Task RunReconciliationAsync();
    Task<bool> ReconciliationFlaggedAsync(FileRef file);

    /// <summary>Runs the reminder job for the contract and returns what was sent.</summary>
    Task<IReadOnlyList<Reminder>> RunRemindersAsync(Guid contractId);
}

public interface ISession
{
    Task<QueryResult> ListContractsAsync(string marker);
    Task<QueryResult> SearchContractsAsync(string term);
    Task<int> CountContractsAsync(string marker);
    Task<Response> GetContractAsync(Guid id);
    Task<int> CountChildRowsAsync(ChildTable table, Guid contractId);
    /// <summary>Reads clause source quotes and extracted text. Returns Ok only if text was actually returned.</summary>
    Task<Response> ReadContractTextAsync(Guid contractId);
    Task<Response> GetFileAsync(FileRef file);
    Task<IReadOnlyList<string>> SearchFilesAsync(string term);
    Task<Response> ApproveValueAsync(Guid valueId);
    Task<Response> AssignActionAsync(Guid actionId, Actor newOwner);
    Task<Response> UpdateAuditEventAsync(Guid id);
    Task<Response> DeleteAuditEventAsync(Guid id);
}
