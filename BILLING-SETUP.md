# LawyerAssistant — billing and legal forms module

This optional module adds lawyer-created case-linked forms and receipts, bilingual (the current portal language), an editable letterhead, A4 browser print / Save as PDF, client-portal publication, and separately opted-in SMTP email delivery.

## What's included

Template dropdown: **Cash receipt, Legal services invoice, Payment voucher, Lease agreement, Legal services agreement, Legal notice**. All six use one document header and A4 layout. Document content is entered and stored by the lawyer; switching the portal language changes field labels, not the legal text that the lawyer typed. Contract/notice examples require lawyer review before legal use.

- **Lawyer/Admin**: `/billing`, `/billing/new`, `/billing/letterhead` (editable Arabic and English office/lawyer names, national ID, both addresses, phone, email, and optional PNG/JPEG logo up to 200KB).
- **Client**: `/billing` shows only **published** forms tied to cases explicitly granted to their registered account. Drafts remain invisible. Revoking case access also removes billing access.
- Each form retains its **letterhead snapshot**, so new changes to an office profile do not change previously created forms. To change a draft's header, create a new draft after editing the letterhead.
- Publishing requires all mandatory form fields and is permanent in this starter implementation. The user may print a draft for checking, but must publish before the client can see it.
- The **Email client** action is *optional*, independent of publishing, and requires explicit confirmation per attempt. Email is delivered only when the client's case record email matches an active registered account already granted access to that case. For privacy, no arbitrary recipient field is exposed.
- Email contains the reference, the entered form fields and a secure portal link. **It does not attach a server-generated PDF**; the print button uses the browser's native Print / Save as PDF. If you need automatic PDF attachments, that requires a separate server-side PDF renderer and validation.
- A default gold scales symbol is used until a lawyer uploads their own logo. **The personal data visible in the supplied reference image is NOT copied to the software.**

## Installation / migration

1. **Back up PostgreSQL and uploaded documents** before applying the changes.
2. Add the files from this package (or apply the incremental patch). It includes migration `20261016180000_AddBillingForms`, which creates `BillingForms` and `BillingProfiles` without dropping existing case, invoice, or client tables.
3. Run `dotnet build LawyerAssistant.slnx`, `dotnet test LawyerAssistant.slnx`.
4. Start your PostgreSQL Docker service, then API in Development (`dotnet run --project src/LawyerAssistant.Api`) to automatically apply the migration. In production run EF migrations as a deployment step rather than applying them on each app startup.
5. Start the Web app (`dotnet watch --project src/LawyerAssistant.Web`), sign in as a lawyer, visit **Billing & legal forms → Edit letterhead**, fill and save both language versions and upload a logo.
6. Select **Create form**, choose a visible case and document type, fill the fields and **Save draft**. Preview and **Print / Save PDF**. When ready, select **Publish to client portal**. A registered client can view it only after you have granted the client access to that case.

## Optional email (SMTP)

Email is disabled until the following **API** settings are configured securely using User Secrets (development) or a secrets manager (production). Use SMTP submission with STARTTLS, normally on port 587. Never commit credentials or use the default development password.

```powershell
# Replace these example values with your actual provider settings.
dotnet user-secrets set "Smtp:Host" "smtp.your-provider.com" --project .\src\LawyerAssistant.Api
dotnet user-secrets set "Smtp:Port" "587" --project .\src\LawyerAssistant.Api
dotnet user-secrets set "Smtp:From" "billing@yourdomain.com" --project .\src\LawyerAssistant.Api
dotnet user-secrets set "Smtp:Username" "billing@yourdomain.com" --project .\src\LawyerAssistant.Api
dotnet user-secrets set "Smtp:Password" "YOUR-APP-SPECIFIC-SMTP-PASSWORD" --project .\src\LawyerAssistant.Api
dotnet user-secrets set "Billing:PortalBaseUrl" "https://app.yourdomain.com/" --project .\src\LawyerAssistant.Api
```

The `Billing:PortalBaseUrl` must be a real **HTTPS** URL reachable by your clients. VS Code *private* dev tunnel links usually are not appropriate for sending to actual clients. Restart the API after setting the secrets. The mailer sends only if the form was published and the target email belongs to a client account linked to that case. SMTP errors do **not** mark the form emailed. Delivery to the SMTP server is not proof of receipt or reading.

## Security and testing

- This uses the existing JWT and case-level authorization policies; the API validates template keys and values rather than trusting the browser. Client rows are restricted server-side. There is no public unauthenticated receipt-download URL.
- Try client A with case A and client B with case B; verify A cannot see B's billing form (API and UI). Verify drafts do not appear even for an authorized client. Verify the lawyer can edit only draft forms. Confirm an emailed link requires portal sign-in.
- Test printing at A4 portrait with English and Arabic, various document lengths, logo, and multi-line content. When printing a large agreement, a second A4 page may be needed.
- Use your usual PostgreSQL/database and document file backups. The new letterheads and forms are stored in PostgreSQL.
- This package has been statically reviewed, but this environment does not provide the .NET 10 SDK or PostgreSQL to compile or integration-test it; follow the build and migration checks on your Windows computer before using client data.
