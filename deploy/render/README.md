# LawyerAssistant: Render Free testing deployment

**Fictional test data ONLY.** This is NOT an approved production configuration for legal files or real user accounts. Render Free has ephemeral application storage, a database that expires after 30 days, and no persistent disks or backups. Do not import a real database or upload real documents.

## Files added

- `/render.yaml` — Render Blueprint: one Free Docker Web Service + one Free Postgres instance, both Frankfurt region.
- `/deploy/render/Dockerfile` — .NET 10 build for API, Web, and launcher.
- `/deploy/render/launcher/LawyerAssistant.RenderLauncher.csproj` and `Program.cs` — converts Render PostgreSQL URI into Npgsql settings, applies EF migrations, seeds the demo administrator, then starts two applications.
- `/.dockerignore` — removes dev outputs and sensitive files from Docker build context.

No original application source files are replaced. The public Web listens on `$PORT` (default 10000) and the API on **127.0.0.1:5114** inside the same container. Web calls API server-side via `Api__BaseUrl`. HTTPS is terminated by Render.

## Instructions on Windows (PowerShell)

1. Back up your working project; make sure the latest fixes are already copied into it and `dotnet build LawyerAssistant.slnx` works.
2. Extract the accompanying ZIP **inside `C:\LawyerAssistant`**, preserving directory structure. Don't extract it into `C:\LawyerAssistant\LA_render_bundle`.
3. Review `git status` and ensure no secrets/confidential files are staged.
4. Commit and push **the branch you want Render to deploy**:

```powershell
cd C:\LawyerAssistant
dotnet build LawyerAssistant.slnx
git status
git add render.yaml .dockerignore deploy/render
# Review staged paths; do not commit passwords or sensitive data:
git diff --cached --name-only
git diff --cached --check
git commit -m "Add Render Free demo Blueprint"
git push -u origin HEAD
```

If your latest **application** changes remain uncommitted, commit/push those reviewed source changes too. Render only builds what's on GitHub, not your Windows working folder.

## On Render

1. In the Render Dashboard, select the intended workspace **My Workspace**.
2. Choose **New → Blueprint** and connect `mrm3taz/LawyerAssistant`, selecting the branch that contains `render.yaml` and the latest application code. If only a different branch appears, stop rather than deploy stale code.
3. Review the resources and verify **both plans say Free**. A Free web service may lack enough RAM for two .NET servers: if Render reports OOM, stop and decide whether to use paid hosting; do NOT downgrade security settings to compensate.
4. Supply **new, demo-only** values for `Seed__AdminEmail` and `Seed__AdminPassword` when prompted. Use a unique strong password, not your laptop/local or production admin password. Render automatically generates `Jwt__Key` and its database credentials; never commit them.
5. Apply the Blueprint. Wait for build + deploy. Render's service logs should show database initialization and the Web listening on `$PORT`. On first start, all EF migrations will be applied against the new disposable DB.
6. Open the service URL shown by Render (usually `https://lawyerassistant-demo.onrender.com`) and sign in with the demo admin. Test only fictional cases, clients, tenants, bills and calendar records.

## Expected limitations

- Collabora: no Collabora container; Office editor won't function.
- Uploaded documents/files and Data Protection keys: lost on container restart or when Render sleeps. Do not rely on document uploads, even for testing persistence.
- Email: Free web services block outbound SMTP ports 25, 465, and 587. SMS also needs its own provider, account, and consent.
- Automatic billing runs only while the service is awake; a Free service sleeps after roughly 15 minutes without activity. Treat recurring invoice timing as **not reliable** on Free.
- Free Postgres is restricted to a single database per workspace, 1 GB, and expires after 30 days. No automated backup.
- Free web service memory is limited: the .NET API + Blazor Server may fail with OOM. This setup cannot guarantee successful operation on Free.
- Public registration and document endpoints follow your currently pushed API code; this packaging does not add new auth or document security controls. It does not make your app production-ready.

## After deploy

Check the Build Logs and Runtime Logs. If the build fails, send the **first compiler/build error**; if it boots then fails, send the first fatal exception (never include secrets or client data).

Do not make Render changes or authorize paid resources until you have reviewed the resulting Blueprint plan in the Dashboard.
