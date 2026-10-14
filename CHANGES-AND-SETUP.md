# LawyerAssistant — changes, setup and persistence

This package is based on the **uploaded local project**, with source comparison against the accessible GitHub repository. It includes user-menu and dashboard navigation fixes, account-role and email validation fixes, dated case notes, a calendar and scheduling API/UI, unified case access, and a Collabora Online / LibreOffice-based WOPI integration.

## Apply changes

If using the patch on an unchanged checkout of the uploaded revision, run `git apply LawyerAssistant-changes.patch`. If your GitHub checkout has changed since the uploaded archive, first compare the updated project rather than blindly applying the patch. The ZIP contains all updated source files.

## Start existing system

1. Install the **.NET 10 SDK** and Docker Engine + Docker Compose.
2. From the repository directory, run `docker compose up -d db`. The pre-existing `pgdata` named volume holds PostgreSQL 17 data. **Never run `docker compose down -v` unless you intend to delete the database.** Keep the same Compose project name/directory so the same volume is reused.
3. In development, the API applies EF Core migrations at startup (`InitializeDatabaseAsync(migrate: true)`); the newly added `20261014120000_AddScheduledCaseNotes` adds a nullable scheduling column and preserves existing notes. For production, explicitly run migrations before deployment. Make a backup first.
4. In separate terminals, run `dotnet run --project src/LawyerAssistant.Api` and `dotnet run --project src/LawyerAssistant.Web` with valid local settings. Adjust the existing `Api:BaseUrl` and database connection string as needed.
5. Sign up publicly to create a **Client** account. A staff user with access to a case selects Access management → Client and enters the registered account's email; no administrator approval is required. Lawyers and admin accounts cannot be self-created by this endpoint.

## Database & file persistence

- The Compose file already mounts `pgdata:/var/lib/postgresql/data`; normal container restarts and `docker compose down` do not erase it. However, switching Compose project names creates a different volume. Check `docker volume ls` if data appears missing.
- In development, the seeder now creates an initial admin if missing but **never resets existing administrator passwords**.
- Back up PostgreSQL with `./scripts/backup-db.sh` (writes a timestamped `.backup`) and restore with `./scripts/restore-db.sh my-file.backup` (destructive; requires confirmation).
- Uploaded documents are **not stored in PostgreSQL**. Back up `src/LawyerAssistant.Api/App_Data/files` or whichever directory you configure via `Storage__RootPath`. Copy it to persistent storage; never keep production files only inside an ephemeral app container.
- For production, set `ConnectionStrings__Default`, `Jwt__Key`, `Seed__AdminEmail`, `Seed__AdminPassword`, `Storage__RootPath`, and other secrets as environment variables or a secrets manager. Avoid committed development passwords.
- A sound backup covers **both** database and file storage, with regular restore tests. Automate encrypted off-machine copies and restrict access to the backups.

## Calendar & reminders

- Case notes may optionally have a date. Dated notes appear in the calendar and dashboard's Upcoming deadlines list, with a case number linked back to the case.
- Calendar users can view appointments and deadlines associated with their accessible cases; staff can create deadlines/hearings/meetings/consultations, complete deadlines and remove events. Access checks are enforced in the API.
- The existing `DeadlineReminderJob` currently **logs** reminder messages; it does not send email/SMS/push notifications. Scheduled notes appear in the UI and do not themselves trigger outbound notifications.
- Dates for note-only reminders are stored at **12:00 UTC** to keep the chosen calendar day consistent. Appointment times are entered and displayed as UTC in this initial implementation. Before an international rollout, add explicit timezone preferences and localized date-time conversion.

## Collabora CODE online editing (requires server setup)

Collabora Online is a browser office editor based on LibreOffice, not the LibreOffice desktop UI embedded as-is. The WOPI host endpoints are in `LawyerAssistant.Api/Office` and `/wopi/files/...`. New documents are minimal DOCX files; online edits create new `DocumentVersion` records and stored file copies. Supported extensions: `.docx`, `.odt`, `.xlsx`, `.ods`, `.pptx`, `.odp`.

1. Deploy a Collabora Online CODE server separately, or use the optional dev profile in `docker-compose.yml` if configured. Ensure both the browser and API can reach Collabora's discovery/editor URLs, and **Collabora can reach the API's `/wopi/files/...` endpoints**. Set appropriate Collabora trusted WOPI host rules.
2. Set these **API configuration** environment variables (examples depend on your actual network/reverse proxy):
   - `Office__CollaboraDiscoveryUrl=https://office.example.com/hosting/discovery`
   - `Office__WopiPublicBaseUrl=https://api.example.com/` (externally reachable **API** origin; include a trailing slash)
   - `Office__SigningKey=<unique cryptographically random secret at least 32 characters long>`
3. Use **HTTPS** and a reverse proxy on the public network. For local HTTP testing only, align the Collabora server, API and browser network addresses. The app needs the discovery URL to respond with an `edit` action for the requested extension. The editor is launched via a form POST that keeps its WOPI token out of the URL.
4. In a case's Files tab, select **New document** → **Create and edit**. For an existing modern document, select the edit icon. The editor opens inside the `/documents/{id}/edit` page.

**Production hardening required before rollout:** `OfficeLocks` currently uses **in-memory locks for one API instance**; replace it with shared persistent locks for multiple API nodes and crash recovery. Add Collabora WOPI proof validation and network restrictions, robust concurrency retries/version checks, security headers, and integration tests against the deployed Collabora CODE version. CODE and public URL configuration are external prerequisites. This integration is not a verified production deployment.

## Testing checklist (requires .NET/Docker runtime)

1. `dotnet build LawyerAssistant.slnx` and `dotnet test LawyerAssistant.slnx`.
2. With an existing DB backup, run the API migration and confirm prior cases, notes, and documents remain.
3. Verify the menu opens by mouse and keyboard; its links and sign-out work.
4. Verify dashboard cards and per-status counts navigate with the correct filter.
5. Verify dated notes appear on dashboard/calendar for staff; private notes never appear to clients.
6. Verify a self-registered client logs in but sees no cases until case access is granted, and access revocation removes visibility.
7. Verify email invalid examples (`foo`, `foo@bar`, `foo.bar`) are rejected by UI and API.
8. With CODE configured, verify new DOCX creation, editing, saving and version history. Test two simultaneous edits, malformed WOPI tokens, and revoked access.
9. Stop/start containers; confirm PostgreSQL and files persist. Back up and restore to a separate environment.

**Verification in this editing environment:** Static source review and patch checks only. The .NET SDK and Docker engine were unavailable, so the application was not compiled or integration-tested here. GitHub repository access was confirmed, but no changes have been pushed to the remote repository.
