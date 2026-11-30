using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Cases;
using LawyerAssistant.Application.Common;
using LawyerAssistant.Application.Documents;
using LawyerAssistant.Contracts.Documents;
using LawyerAssistant.Domain.Common;
using LawyerAssistant.Domain.Documents;
using LawyerAssistant.Infrastructure.Identity;
using LawyerAssistant.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Api.Office;

/// <summary>WOPI host for Collabora Online CODE; tokens are document-scoped and signed.</summary>
public sealed class OfficeService(
    AppDbContext db, IFileStorage storage, ICurrentUser currentUser,
    UserManager<AppUser> users, IConfiguration config, HttpClient http)
{
    private static readonly HashSet<string> Editable = [".docx", ".odt", ".xlsx", ".ods", ".pptx", ".odp"];
    private const int TokenHours = 8;
    private const int MaxBytes = 25 * 1024 * 1024;

    private byte[] SigningKey()
    {
        var value = config["Office:SigningKey"];
        if (string.IsNullOrWhiteSpace(value) || value.Length < 32)
            throw new InvalidOperationException("Configure Office:SigningKey (at least 32 random characters).");
        return Encoding.UTF8.GetBytes(value);
    }

    private string MakeToken(Guid documentId, Guid userId, long expiry)
    {
        var data = $"{documentId:N}:{userId:N}:{expiry}:{Guid.NewGuid():N}";
        var bytes = Encoding.UTF8.GetBytes(data);
        var signature = HMACSHA256.HashData(SigningKey(), bytes);
        return Base64Url(bytes) + "." + Base64Url(signature);
    }

    private static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    private static byte[] FromBase64Url(string input)
    {
        var s = input.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(s.PadRight((s.Length + 3) / 4 * 4, '='));
    }

    private async Task<(LegalDocument Document, DocumentVersion Version, AppUser User)> GetAuthorizedAsync(
        Guid documentId, string token, bool write, CancellationToken ct)
    {
        try
        {
            var bits = token.Split('.');
            if (bits.Length != 2) throw new FormatException();
            var payload = FromBase64Url(bits[0]);
            var signature = FromBase64Url(bits[1]);
            if (!CryptographicOperations.FixedTimeEquals(HMACSHA256.HashData(SigningKey(), payload), signature))
                throw new FormatException();
            var parts = Encoding.UTF8.GetString(payload).Split(':');
            if (parts.Length != 4 || !Guid.TryParseExact(parts[0], "N", out var id) || id != documentId ||
                !Guid.TryParseExact(parts[1], "N", out var userId) ||
                !long.TryParse(parts[2], out var expiry) || DateTimeOffset.UtcNow.ToUnixTimeSeconds() >= expiry)
                throw new FormatException();

            var account = await users.FindByIdAsync(userId.ToString());
            if (account is null || !account.IsActive) throw new ForbiddenException("Office session expired or revoked.");
            var roles = await users.GetRolesAsync(account);
            var doc = await db.Documents.AsNoTracking().FirstOrDefaultAsync(d => d.Id == documentId, ct)
                ?? throw new NotFoundException("Document not found.");
            var allowed = roles.Contains(Roles.Admin) ||
                (roles.Contains(Roles.Lawyer) && await db.Cases.AnyAsync(c => c.Id == doc.CaseId &&
                    (c.ResponsibleLawyerId == userId || c.LawyerAccesses.Any(a => a.UserId == userId)), ct));
            if (!allowed || (write && !roles.Contains(Roles.Admin) && !roles.Contains(Roles.Lawyer)))
                throw new ForbiddenException("Office access denied.");
            var version = await db.DocumentVersions.AsNoTracking()
                .Where(v => v.LegalDocumentId == documentId)
                .OrderByDescending(v => v.VersionNumber).FirstOrDefaultAsync(ct)
                ?? throw new NotFoundException("File not found.");
            return (doc, version, account);
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException)
        {
            throw new ForbiddenException("Invalid or expired office access token.");
        }
    }

    public async Task<OfficeSessionDto> SessionAsync(Guid documentId, CancellationToken ct)
    {
        if (!currentUser.IsStaff() || currentUser.UserId is not { } userId)
            throw new ForbiddenException("Only staff can edit documents.");
        var doc = await db.Documents.AsNoTracking().FirstOrDefaultAsync(d => d.Id == documentId, ct)
            ?? throw new NotFoundException("Document not found.");
        await CaseAccess.GetAccessibleAsync(db, currentUser, doc.CaseId, ct);
        var version = await db.DocumentVersions.AsNoTracking()
            .Where(v => v.LegalDocumentId == documentId).OrderByDescending(v => v.VersionNumber)
            .FirstOrDefaultAsync(ct) ?? throw new NotFoundException("File not found.");
        var extension = Path.GetExtension(version.FileName).ToLowerInvariant();
        if (!Editable.Contains(extension)) throw new BadRequestException("Only modern Office or OpenDocument files can be edited online.");

        var discovery = config["Office:CollaboraDiscoveryUrl"];
        var publicBase = config["Office:WopiPublicBaseUrl"];
        if (string.IsNullOrWhiteSpace(discovery) || string.IsNullOrWhiteSpace(publicBase) ||
            !Uri.TryCreate(discovery, UriKind.Absolute, out var discoveryUri) ||
            !Uri.TryCreate(publicBase, UriKind.Absolute, out var baseUri) ||
            discoveryUri.Scheme is not ("http" or "https") || baseUri.Scheme is not ("http" or "https"))
            throw new InvalidOperationException("Configure Office:CollaboraDiscoveryUrl and Office:WopiPublicBaseUrl.");

        // Discovery URL is explicitly administrator-configured; never pass a user-controlled URL.
        using var response = await http.GetAsync(discoveryUri, ct);
        response.EnsureSuccessStatusCode();
        var xml = XDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        var action = xml.Descendants("action").FirstOrDefault(a =>
            (string?)a.Attribute("ext") == extension.TrimStart('.') && (string?)a.Attribute("name") == "edit");
        var url = (string?)action?.Attribute("urlsrc");
        if (string.IsNullOrWhiteSpace(url)) throw new InvalidOperationException("Collabora does not advertise editing for this format.");
        url = Regex.Replace(url, "<[^>]+>", ""); // strip optional WOPI discovery placeholder tags
        var wopiSrc = new Uri(baseUri, $"wopi/files/{documentId}").ToString();
        url += (url.Contains('?') ? (url.EndsWith('?') || url.EndsWith('&') ? "" : "&") : "?") +
               "WOPISrc=" + Uri.EscapeDataString(wopiSrc);

        var expires = DateTimeOffset.UtcNow.AddHours(TokenHours);
        return new OfficeSessionDto(url, MakeToken(documentId, userId, expires.ToUnixTimeSeconds()), expires.ToUnixTimeMilliseconds());
    }

    public async Task<object> FileInfoAsync(Guid id, string token, CancellationToken ct)
    {
        var (doc, version, user) = await GetAuthorizedAsync(id, token, true, ct);
        return new
        {
            BaseFileName = version.FileName, Size = version.SizeBytes,
            OwnerId = doc.CaseId.ToString("N"), UserId = user.Id.ToString("N"),
            UserFriendlyName = user.FullName, Version = version.VersionNumber.ToString(),
            UserCanWrite = true, ReadOnly = false, SupportsUpdate = true,
            SupportsLocks = true, SupportsGetLock = true, UserCanNotWriteRelative = true,
            UserCanRename = false, DisableExport = false
        };
    }

    public async Task<(Stream Data, string ContentType)> FileAsync(Guid id, string token, CancellationToken ct)
    {
        var (_, version, _) = await GetAuthorizedAsync(id, token, false, ct);
        return (await storage.OpenReadAsync(version.StoragePath, ct), version.ContentType);
    }

    public async Task SaveAsync(Guid id, string token, Stream body, CancellationToken ct)
    {
        var (doc, latest, _) = await GetAuthorizedAsync(id, token, true, ct);
        using var buffer = new MemoryStream();
        var chunk = new byte[64 * 1024];
        int read;
        while ((read = await body.ReadAsync(chunk, ct)) > 0)
        {
            if (buffer.Length + read > MaxBytes)
                throw new BadRequestException("Document exceeds the 25 MB limit.");
            await buffer.WriteAsync(chunk.AsMemory(0, read), ct);
        }
        if (buffer.Length == 0)
            throw new BadRequestException("Document must not be empty.");
        buffer.Position = 0;
        var path = await storage.SaveAsync(buffer, latest.FileName, ct);
        db.DocumentVersions.Add(new DocumentVersion
        {
            LegalDocumentId = doc.Id, VersionNumber = latest.VersionNumber + 1,
            FileName = latest.FileName, ContentType = latest.ContentType,
            SizeBytes = buffer.Length, StoragePath = path
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task<DocumentDto> CreateAsync(Guid caseId, NewOfficeDocumentRequest req,
        UploadDocumentHandler uploader, CancellationToken ct)
    {
        if (!currentUser.IsStaff()) throw new ForbiddenException("Only staff may create documents.");
        await CaseAccess.GetAccessibleAsync(db, currentUser, caseId, ct);
        var title = req.Title?.Trim() ?? "";
        if (title.Length is < 1 or > 200 || title.Contains('/') || title.Contains('\\'))
            throw new BadRequestException("Enter a document title (1 to 200 characters, without path separators).");
        if (await db.Documents.AnyAsync(d => d.CaseId == caseId && d.Title == title, ct))
            throw new ConflictException("A document with this title already exists.");

        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            Write(zip, "[Content_Types].xml", """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/></Types>""");
            Write(zip, "_rels/.rels", """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/></Relationships>""");
            Write(zip, "word/document.xml", """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:body><w:p/></w:body></w:document>""");
        }
        stream.Position = 0;
        return await uploader.HandleAsync(caseId, title, false, title + ".docx",
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document", stream, ct);
    }

    private static void Write(ZipArchive zip, string name, string content)
    {
        using var writer = new StreamWriter(zip.CreateEntry(name).Open(), new UTF8Encoding(false));
        writer.Write(content);
    }
}
