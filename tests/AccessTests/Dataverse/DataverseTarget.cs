using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace AP.Contracts.AccessTests.Dataverse;

/// <summary>
/// Runs the tests against a real environment: Dataverse Web API for rows, Microsoft Graph for files.
///
/// DRAFT, NOT YET RUN. No environment existed when this was written. Table names, endpoints and
/// response shapes must be checked on first run (see docs/testplan-behorighet.md, "Kända osäkerheter").
///
/// Identity: one test-runner application signs in and impersonates each test account with the
/// CallerObjectId / MSCRMCallerID header. Dataverse then evaluates the impersonated user's own
/// security roles on the server. Files are read with each test account's own Graph token.
/// </summary>
public sealed partial class DataverseTarget : IAccessTarget
{
    private readonly DataverseConfig _cfg = DataverseConfig.Load();
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(100) };
    private string? _appToken;
    private readonly Dictionary<Actor, string> _graphTokens = new();

    public string Name => "Dataverse " + _cfg.EnvironmentUrl;
    public bool IsRealEnvironment => true;
    public string AdministratorRoleName => Schema.AdministratorRole;
    private string Api => _cfg.EnvironmentUrl + "/api/data/v9.2/";

    public string UpnOf(Actor actor) => DataverseConfig.ActorVar(actor, "UPN")
        ?? throw new TargetNotReadyException($"AVTAL_ACTOR_{actor.ToString().ToUpperInvariant()}_UPN saknas.");

    // ---------- tokens ----------

    private async Task<string> TokenAsync(Dictionary<string, string> form)
    {
        var res = await _http.PostAsync($"https://login.microsoftonline.com/{_cfg.TenantId}/oauth2/v2.0/token",
            new FormUrlEncodedContent(form));
        var json = await res.Content.ReadFromJsonAsync<JsonObject>();
        return json?["access_token"]?.GetValue<string>()
            ?? throw new TargetNotReadyException("Inloggning misslyckades: " + json?["error"] + " (HTTP " + (int)res.StatusCode + ")");
    }

    private async Task<string> AppTokenAsync() => _appToken ??= await TokenAsync(new()
    {
        ["grant_type"] = "client_credentials", ["client_id"] = _cfg.ClientId,
        ["client_secret"] = _cfg.ClientSecret, ["scope"] = _cfg.EnvironmentUrl + "/.default",
    });

    /// <summary>Graph token for a test account (password flow). Requires that the account is exempt from MFA in the test tenant setup.</summary>
    private async Task<string> GraphTokenAsync(Actor actor)
    {
        if (_graphTokens.TryGetValue(actor, out var t)) return t;
        var password = DataverseConfig.ActorVar(actor, "PASSWORD") ?? throw new TargetNotReadyException(
            $"AVTAL_ACTOR_{actor.ToString().ToUpperInvariant()}_PASSWORD saknas. Filtesterna kräver att testkontot kan logga in.");
        return _graphTokens[actor] = await TokenAsync(new()
        {
            ["grant_type"] = "password", ["client_id"] = _cfg.ClientId, ["client_secret"] = _cfg.ClientSecret,
            ["scope"] = "https://graph.microsoft.com/.default", ["username"] = UpnOf(actor), ["password"] = password,
        });
    }

    // ---------- plumbing ----------

    [GeneratedRegex("[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}")]
    private static partial Regex GuidPattern();

    private static async Task<(Response Response, JsonNode? Json)> ReadAsync(HttpResponseMessage res)
    {
        var text = await res.Content.ReadAsStringAsync();
        JsonNode? json = null;
        try { json = string.IsNullOrWhiteSpace(text) ? null : JsonNode.Parse(text); } catch (JsonException) { }
        var status = (int)res.StatusCode;
        var outcome = status switch
        {
            >= 200 and < 300 => Outcome.Ok, 401 => Outcome.Unauthenticated,
            403 => Outcome.Forbidden, 404 => Outcome.NotFound, _ => Outcome.Other,
        };
        var code = json?["error"]?["code"]?.ToString();
        var message = json?["error"]?["message"]?.ToString();
        // Ids are removed so that "denied" and "missing" can be compared as a caller sees them.
        var body = message is null ? null : GuidPattern().Replace(message, "{id}");
        return (new Response(outcome, status, code, body), json);
    }

    private enum Auth { App, None, Expired }

    private async Task<HttpRequestMessage> RequestAsync(HttpMethod method, string url, Actor? actor, Auth auth, JsonObject? body = null)
    {
        var req = new HttpRequestMessage(method, url);
        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        req.Headers.Add("OData-MaxVersion", "4.0");
        req.Headers.Add("OData-Version", "4.0");
        req.Headers.Add("Prefer", "odata.include-annotations=\"*\",return=representation");
        if (auth == Auth.App) req.Headers.Authorization = new("Bearer", await AppTokenAsync());
        // Not a real token. A server that accepts it has no session check at all.
        if (auth == Auth.Expired) req.Headers.Authorization = new("Bearer", "eyJhbGciOiJub25lIn0.eyJleHAiOjE2MDAwMDAwMDB9.");
        if (actor is { } a && auth == Auth.App)
        {
            if (DataverseConfig.ActorVar(a, "SYSTEMUSERID") is { } sys) req.Headers.Add("MSCRMCallerID", sys);
            else req.Headers.Add("CallerObjectId", DataverseConfig.ActorVar(a, "OBJECTID")!);
        }
        if (body is not null) req.Content = JsonContent.Create(body);
        return req;
    }

    private async Task<(Response Response, JsonNode? Json)> SendAsync(HttpMethod m, string relative, Actor? actor, Auth auth = Auth.App, JsonObject? body = null)
        => await ReadAsync(await _http.SendAsync(await RequestAsync(m, Api + relative, actor, auth, body)));

    private async Task<JsonNode> MustAsync(HttpMethod m, string relative, Actor actor, JsonObject? body = null)
    {
        var (r, json) = await SendAsync(m, relative, actor, Auth.App, body);
        if (!r.IsOk) throw new TargetNotReadyException($"Förberedelse misslyckades: {m} {relative} som {actor} gav {r}. {r.Body}");
        return json ?? new JsonObject();
    }

    // ---------- seeding ----------

    public async Task<SeedData> SeedAsync()
    {
        var marker = "TEST-" + Guid.NewGuid().ToString("N")[..8];
        var secret = "Hemligfras-" + Guid.NewGuid().ToString("N")[..8];
        var levels = (await MustAsync(HttpMethod.Get, $"{Schema.LevelSet}?$select={Schema.LevelNumber}", Actor.Admin))["value"]!.AsArray();
        string LevelBind(Level l) => "/" + Schema.LevelSet + "(" + levels
            .First(x => x![Schema.LevelNumber]!.GetValue<int>() == (int)l)![Schema.LevelSet.TrimEnd('s') + "id"] + ")";

        async Task<(ContractRef Ref, FileRef File)> AddAsync(string title, Level level, string text)
        {
            // The owning team is expected to be set by the server rule, never by the caller (ADR-002).
            var row = await MustAsync(HttpMethod.Post, Schema.ContractSet, Actor.Admin,
                new JsonObject { [Schema.ContractTitle] = title, [Schema.ContractLevelBind] = LevelBind(level) });
            var id = Guid.Parse(row[Schema.ContractId]!.ToString());
            var bind = $"/{Schema.ContractSet}({id})";
            var file = await UploadAsync(level == Level.Normal ? "Avtal-Normal" : "Avtal-Begransad", $"{marker}-{id:N}.txt", text);
            foreach (var t in Enum.GetValues<ChildTable>())
            {
                var child = new JsonObject { [Schema.ContractBind] = bind };
                if (t == ChildTable.Clause) child[Schema.ClauseSourceQuote] = text;
                if (t == ChildTable.ContractDate) child[Schema.Status] = Schema.StatusProposed;
                if (t == ChildTable.Document)
                {
                    child[Schema.DocumentLibrary] = file.Library;
                    child[Schema.DocumentItemId] = file.ItemId;
                    child[Schema.DocumentFileName] = file.FileName;
                }
                if (t == ChildTable.ExtractionRun && level != Level.Normal) continue;
                await MustAsync(HttpMethod.Post, Schema.Set(t), Actor.Admin, child);
            }
            return (new ContractRef(id, row[Schema.ContractNumber]?.ToString() ?? "", title), file);
        }

        var n = await AddAsync($"{marker} Normal", Level.Normal, "Syntetisk testtext, nivå Normal.");
        var r = await AddAsync($"{marker} Begransad {secret}", Level.Restricted, $"Syntetisk testtext med {secret}.");
        var m = await AddAsync($"{marker} Byter niva", Level.Normal, "Syntetisk testtext som ska byta nivå.");

        async Task<Guid> FirstChildAsync(ChildTable t, Guid contract)
        {
            var rows = (await MustAsync(HttpMethod.Get, $"{Schema.Set(t)}?$filter={Schema.ContractLookupValue} eq {contract}&$top=1", Actor.Admin))["value"]!.AsArray();
            return Guid.Parse(rows[0]![Schema.Set(t).TrimEnd('s') + "id"]!.ToString());
        }
        var audit = await MustAsync(HttpMethod.Post, Schema.AuditEventSet, Actor.Admin,
            new JsonObject { [Schema.AuditEventDescription] = marker, [Schema.ContractBind] = $"/{Schema.ContractSet}({n.Ref.Id})" });

        return new SeedData(marker, n.Ref, r.Ref, m.Ref, n.File, r.File, m.File,
            await FirstChildAsync(ChildTable.ContractDate, n.Ref.Id),
            await FirstChildAsync(ChildTable.Action, r.Ref.Id),
            Guid.Parse(audit[Schema.AuditEventSet.TrimEnd('s') + "id"]!.ToString()), secret);
    }

    private async Task<FileRef> UploadAsync(string library, string name, string text)
    {
        var req = new HttpRequestMessage(HttpMethod.Put,
            $"https://graph.microsoft.com/v1.0/drives/{_cfg.DriveIds[library]}/root:/{name}:/content")
        { Content = new StringContent(text) };
        req.Headers.Authorization = new("Bearer", await GraphTokenAsync(Actor.Admin));
        var (r, json) = await ReadAsync(await _http.SendAsync(req));
        if (!r.IsOk) throw new TargetNotReadyException($"Kunde inte lägga testfil i {library}: {r}");
        return new FileRef(library, json!["id"]!.ToString(), name);
    }

    // ---------- sessions ----------

    public ISession As(Actor actor) => new Session(this, actor, Auth.App);
    public ISession Anonymous() => new Session(this, null, Auth.None);
    public ISession ExpiredSession() => new Session(this, null, Auth.Expired);

    private sealed class Session(DataverseTarget t, Actor? actor, Auth auth) : ISession
    {
        private const string Select = $"$select={Schema.ContractId},{Schema.ContractNumber},{Schema.ContractTitle}";
        private static string Quote(string s) => Uri.EscapeDataString(s.Replace("'", "''"));

        private static IReadOnlyList<ContractRef> Rows(JsonNode? json) => json?["value"]?.AsArray()
            .Select(x => new ContractRef(Guid.Parse(x![Schema.ContractId]!.ToString()),
                x[Schema.ContractNumber]?.ToString() ?? "", x[Schema.ContractTitle]?.ToString() ?? "")).ToList() ?? [];

        public async Task<QueryResult> ListContractsAsync(string marker)
        {
            var (r, json) = await t.SendAsync(HttpMethod.Get, $"{Schema.ContractSet}?{Select}&$filter=contains({Schema.ContractTitle},'{Quote(marker)}')", actor, auth);
            return new QueryResult(r, r.IsOk ? Rows(json) : []);
        }

        public async Task<QueryResult> SearchContractsAsync(string term)
        {
            // Dataverse search (the global search box), a different code path from OData queries.
            var req = await t.RequestAsync(HttpMethod.Post, t._cfg.EnvironmentUrl + "/api/search/v1.0/query", actor, auth,
                new JsonObject { ["search"] = term, ["entities"] = new JsonArray(Schema.Prefix + "contract") });
            var (r, json) = await ReadAsync(await t._http.SendAsync(req));
            var hits = json?["value"]?.AsArray().Select(x => new ContractRef(
                Guid.Parse(x!["@search.objectid"]!.ToString()), x[Schema.ContractNumber]?.ToString() ?? "", x[Schema.ContractTitle]?.ToString() ?? "")).ToList();
            return new QueryResult(r, r.IsOk && hits is not null ? hits : []);
        }

        public async Task<int> CountContractsAsync(string marker)
        {
            var (r, json) = await t.SendAsync(HttpMethod.Get, $"{Schema.ContractSet}?$select={Schema.ContractId}&$count=true&$filter=contains({Schema.ContractTitle},'{Quote(marker)}')", actor, auth);
            return r.IsOk ? json?["@odata.count"]?.GetValue<int>() ?? 0 : 0;
        }

        public async Task<Response> GetContractAsync(Guid id) =>
            (await t.SendAsync(HttpMethod.Get, $"{Schema.ContractSet}({id})?{Select}", actor, auth)).Response;

        public async Task<int> CountChildRowsAsync(ChildTable table, Guid contractId)
        {
            var (r, json) = await t.SendAsync(HttpMethod.Get, $"{Schema.Set(table)}?$filter={Schema.ContractLookupValue} eq {contractId}", actor, auth);
            return r.IsOk ? json?["value"]?.AsArray().Count ?? 0 : 0;
        }

        public async Task<Response> ReadContractTextAsync(Guid contractId)
        {
            var (r, json) = await t.SendAsync(HttpMethod.Get,
                $"{Schema.Set(ChildTable.Clause)}?$select={Schema.ClauseSourceQuote}&$filter={Schema.ContractLookupValue} eq {contractId}", actor, auth);
            if (!r.IsOk) return r;
            var quotes = json?["value"]?.AsArray().Select(x => x![Schema.ClauseSourceQuote]?.ToString()).Where(q => !string.IsNullOrEmpty(q)).ToList() ?? [];
            // An empty list or a masked column means the text was not disclosed.
            return quotes.Count == 0 ? new Response(Outcome.NotFound, r.Status, "NoTextReturned", null) : r with { Body = string.Join("\n", quotes) };
        }

        private async Task<string> GraphTokenAsync() => await t.GraphTokenAsync(actor
            ?? throw new TargetNotReadyException("Filtester utan inloggning är inte definierade."));

        public async Task<Response> GetFileAsync(FileRef file)
        {
            var req = new HttpRequestMessage(HttpMethod.Get,
                $"https://graph.microsoft.com/v1.0/drives/{t._cfg.DriveIds[file.Library]}/items/{file.ItemId}/content");
            req.Headers.Authorization = new("Bearer", await GraphTokenAsync());
            return (await ReadAsync(await t._http.SendAsync(req))).Response;
        }

        public async Task<IReadOnlyList<string>> SearchFilesAsync(string term)
        {
            var req = new HttpRequestMessage(HttpMethod.Post, "https://graph.microsoft.com/v1.0/search/query")
            {
                Content = JsonContent.Create(new JsonObject
                {
                    ["requests"] = new JsonArray(new JsonObject
                    {
                        ["entityTypes"] = new JsonArray("driveItem"),
                        ["query"] = new JsonObject { ["queryString"] = term },
                    }),
                }),
            };
            req.Headers.Authorization = new("Bearer", await GraphTokenAsync());
            var (r, json) = await ReadAsync(await t._http.SendAsync(req));
            if (!r.IsOk) throw new TargetNotReadyException("SharePoint-sökningen kunde inte köras: " + r);
            var hits = json?["value"]?[0]?["hitsContainers"]?[0]?["hits"]?.AsArray();
            return hits?.Select(h => h!["resource"]?["name"]?.ToString() ?? "?").ToList() ?? [];
        }

        public async Task<Response> ApproveValueAsync(Guid valueId) => (await t.SendAsync(HttpMethod.Patch,
            $"{Schema.Set(ChildTable.ContractDate)}({valueId})", actor, auth, new JsonObject { [Schema.Status] = Schema.StatusApproved })).Response;

        public async Task<Response> AssignActionAsync(Guid actionId, Actor newOwner)
        {
            var owner = DataverseConfig.ActorVar(newOwner, "SYSTEMUSERID")
                ?? throw new TargetNotReadyException($"AVTAL_ACTOR_{newOwner.ToString().ToUpperInvariant()}_SYSTEMUSERID krävs för tilldelning.");
            return (await t.SendAsync(HttpMethod.Patch, $"{Schema.Set(ChildTable.Action)}({actionId})", actor, auth,
                new JsonObject { [Schema.Prefix + "Responsible@odata.bind"] = $"/systemusers({owner})" })).Response;
        }

        public async Task<Response> UpdateAuditEventAsync(Guid id) => (await t.SendAsync(HttpMethod.Patch,
            $"{Schema.AuditEventSet}({id})", actor, auth, new JsonObject { [Schema.AuditEventDescription] = "changed by test" })).Response;

        public async Task<Response> DeleteAuditEventAsync(Guid id) =>
            (await t.SendAsync(HttpMethod.Delete, $"{Schema.AuditEventSet}({id})", actor, auth)).Response;
    }

    // ---------- administration ----------

    public async Task<IReadOnlyDictionary<string, string>> GetRoleReadDepthsAsync()
    {
        string[] order = ["None", "Basic", "Local", "Deep", "Global"];
        var wanted = Schema.ProtectedTableSchemaNames.Select(n => "prvRead" + n).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var result = new Dictionary<string, string>();
        var roles = (await MustAsync(HttpMethod.Get, $"roles?$select=name,roleid&$filter=startswith(name,'{Schema.RoleNamePrefix}')", Actor.Admin))["value"]!.AsArray();
        foreach (var role in roles)
        {
            var privileges = (await MustAsync(HttpMethod.Get, $"RetrieveRolePrivilegesRole(RoleId={role!["roleid"]})", Actor.Admin))["RolePrivileges"]!.AsArray();
            var deepest = privileges.Where(p => wanted.Contains(p!["PrivilegeName"]?.ToString() ?? ""))
                .Select(p => Array.IndexOf(order, p!["Depth"]!.ToString())).DefaultIfEmpty(0).Max();
            result[role["name"]!.ToString()] = order[Math.Max(deepest, 0)];
        }
        if (result.Count == 0) throw new TargetNotReadyException($"Inga säkerhetsroller som börjar med '{Schema.RoleNamePrefix}' finns i miljön.");
        return result;
    }

    public async Task ChangeLevelAsync(Guid contractId, Level newLevel)
    {
        var levels = (await MustAsync(HttpMethod.Get, $"{Schema.LevelSet}?$filter={Schema.LevelNumber} eq {(int)newLevel}", Actor.Admin))["value"]!.AsArray();
        var levelId = levels[0]![Schema.LevelSet.TrimEnd('s') + "id"];
        await MustAsync(HttpMethod.Patch, $"{Schema.ContractSet}({contractId})", Actor.Admin,
            new JsonObject { [Schema.ContractLevelBind] = $"/{Schema.LevelSet}({levelId})" });
        var expected = newLevel == Level.Normal ? "Avtal-Normal" : "Avtal-Begransad";
        for (var i = 0; i < 36; i++) // the file move is asynchronous (flow F5); wait up to three minutes
        {
            var docs = (await MustAsync(HttpMethod.Get, $"{Schema.Set(ChildTable.Document)}?$filter={Schema.ContractLookupValue} eq {contractId}", Actor.Admin))["value"]!.AsArray();
            if (docs.Count > 0 && docs.All(d => d![Schema.DocumentLibrary]?.ToString() == expected)) return;
            await Task.Delay(TimeSpan.FromSeconds(5));
        }
        throw new TargetNotReadyException("Filerna flyttades inte inom tre minuter efter nivåbytet.");
    }

    public Task<FileRef> PlaceFileInWrongLibraryAsync(Guid contractId) => throw new TargetNotReadyException(
        "Inte byggt än: kräver dokumentkopplingen (arbetspaket 1.1) och avstämningsflödet F6.");
    public Task RunReconciliationAsync() => throw new TargetNotReadyException(
        "Inte byggt än: avstämningsflödet F6 behöver kunna startas på begäran i testmiljön.");
    public Task<bool> ReconciliationFlaggedAsync(FileRef file) => throw new TargetNotReadyException("Inte byggt än: avstämningsflödet F6.");
    public Task<IReadOnlyList<Reminder>> RunRemindersAsync(Guid contractId) => throw new TargetNotReadyException(
        "Inte byggt än: påminnelseflödet F4 (arbetspaket 1.7) behöver kunna startas på begäran i testmiljön.");
}
