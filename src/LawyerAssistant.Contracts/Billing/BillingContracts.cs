namespace LawyerAssistant.Contracts.Billing;

public sealed record BillingField(string Key, string En, string Ar, bool Required = false, string Kind = "text");
public sealed record BillingTemplate(string Key, string Prefix, string En, string Ar, IReadOnlyList<BillingField> Fields);

/// <summary>One template catalog shared by the API validator and the Blazor editor.</summary>
public static class BillingTemplates
{
    public static readonly IReadOnlyList<BillingTemplate> All = new[]
    {
        new BillingTemplate("CashReceipt", "CR", "Cash receipt", "سند قبض", new [] {
            new BillingField("receivedFrom", "Received from", "وصلني من", false),
            new BillingField("amount", "Amount (JOD)", "المبلغ (دينار أردني)", false, "money"),
            new BillingField("amountWords", "Amount in words", "المبلغ كتابة"),
            new BillingField("purpose", "For", "وذلك عن", false, "multiline"),
            new BillingField("paymentMethod", "Payment method", "طريقة الدفع", false),
            new BillingField("chequeNumber", "Cheque / transfer reference", "رقم الشيك / الحوالة"),
            new BillingField("bank", "Bank", "البنك"),
            new BillingField("receivedBy", "Recipient / signature", "اسم وتوقيع المستلم", false)
        }),
        new BillingTemplate("Invoice", "INV", "Legal services invoice", "فاتورة أتعاب خدمات قانونية", new [] {
            new BillingField("service", "Legal services provided", "الخدمات القانونية المقدمة", false, "multiline"),
            new BillingField("amount", "Fees (JOD)", "الأتعاب (دينار أردني)", false, "money"),
            new BillingField("tax", "Tax (JOD, if applicable)", "الضريبة (دينار أردني إن وجدت)", false, "money"),
            new BillingField("dueDate", "Payment due date (YYYY-MM-DD)", "تاريخ الاستحقاق (YYYY-MM-DD)", false, "date"),
            new BillingField("paymentInstructions", "Payment instructions", "تعليمات الدفع", false, "multiline")
        }),
        new BillingTemplate("PaymentVoucher", "PV", "Payment voucher", "سند صرف", new [] {
            new BillingField("paidTo", "Paid to", "صُرف إلى", false),
            new BillingField("amount", "Amount (JOD)", "المبلغ (دينار أردني)", false, "money"),
            new BillingField("purpose", "Reason for payment", "سبب الصرف", false, "multiline"),
            new BillingField("paymentMethod", "Payment method", "طريقة الدفع", false),
            new BillingField("reference", "Transfer / cheque number", "رقم التحويل / الشيك"),
            new BillingField("approvedBy", "Approved by", "الموافقة والتوقيع")
        }),
        new BillingTemplate("LeaseAgreement", "LA", "Lease agreement", "عقد إيجار", new [] {
            new BillingField("landlord", "Landlord name and ID", "اسم المؤجر ورقمه الوطني", false),
            new BillingField("tenant", "Tenant name and ID", "اسم المستأجر ورقمه الوطني", false),
            new BillingField("property", "Property address and description", "عنوان ووصف العقار", false, "multiline"),
            new BillingField("startDate", "Lease start date (YYYY-MM-DD)", "تاريخ بدء الإيجار (YYYY-MM-DD)", false, "date"),
            new BillingField("endDate", "Lease end date (YYYY-MM-DD)", "تاريخ انتهاء الإيجار (YYYY-MM-DD)", false, "date"),
            new BillingField("rent", "Rent amount (JOD)", "الأجرة (دينار أردني)", false, "money"),
            new BillingField("deposit", "Security deposit (JOD)", "التأمين (دينار أردني)", false, "money"),
            new BillingField("terms", "Additional negotiated terms", "الشروط المتفق عليها", false, "multiline")
        }),
        new BillingTemplate("LegalServices", "LS", "Legal services agreement", "اتفاقية خدمات قانونية", new [] {
            new BillingField("party", "Client / contracting party", "الموكل / الطرف المتعاقد", false),
            new BillingField("scope", "Scope of representation", "نطاق التمثيل القانوني", false, "multiline"),
            new BillingField("fees", "Agreed fee (JOD)", "الأتعاب المتفق عليها (دينار أردني)", false, "money"),
            new BillingField("paymentTerms", "Payment schedule", "جدول سداد الأتعاب", false, "multiline"),
            new BillingField("effectiveDate", "Effective date (YYYY-MM-DD)", "تاريخ السريان (YYYY-MM-DD)", false, "date"),
            new BillingField("terms", "Additional terms", "الشروط الإضافية", false, "multiline")
        }),
        new BillingTemplate("LegalNotice", "LN", "Legal notice", "إنذار عدلي / إشعار قانوني", new [] {
            new BillingField("recipient", "Addressee", "المنذر إليه", false),
            new BillingField("address", "Addressee address", "عنوان المنذر إليه", false),
            new BillingField("subject", "Subject", "الموضوع", false),
            new BillingField("body", "Notice text", "نص الإنذار", false, "multiline"),
            new BillingField("deadline", "Response deadline (YYYY-MM-DD)", "مهلة الرد (YYYY-MM-DD)", false, "date"),
            new BillingField("signature", "Issuing lawyer / signature", "المحامي المُنذر / التوقيع", false)
        })
    };
    public static BillingTemplate? Find(string? key) => All.FirstOrDefault(t => t.Key == key);
}

public sealed class BillingProfileDto
{
    public string OfficeNameAr { get; set; } = "";
    public string OfficeNameEn { get; set; } = "";
    public string LawyerNameAr { get; set; } = "";
    public string LawyerNameEn { get; set; } = "";
    public string NationalId { get; set; } = "";
    public string AddressAr { get; set; } = "";
    public string AddressEn { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string? LogoDataUrl { get; set; }
}

public sealed record BillingSaveRequest(Guid CaseId, string TemplateKey, Dictionary<string, string> Fields, Guid? TenantId = null, Guid? LessorClientId = null, Guid? RecipientUserId = null, string? RecipientEmail = null);
public sealed class BillingFormDto
{
    public Guid Id { get; set; }
    public Guid CaseId { get; set; }
    public Guid? TenantId { get; set; }
    public string TenantName { get; set; } = "";
    public Guid? LessorClientId { get; set; }
    public Guid? RecipientUserId { get; set; }
    public string CaseNumber { get; set; } = "";
    public string ClientName { get; set; } = "";
    public string Number { get; set; } = "";
    public decimal? AmountJod { get; set; }
    // For tenant invoices: current balance after applying receipts oldest-first.
    // Null for documents that aren't rent invoices.
    public decimal? RemainingAmountJod { get; set; }
    public decimal? AppliedAmountJod { get; set; }
    public bool AppliesToTenantBalance { get; set; }
    public DateOnly? DueDate { get; set; }
    public DateOnly? BillingPeriodStart { get; set; }
    public DateTime? PaidAtUtc { get; set; }
    public bool IsPaid => PaidAtUtc is not null ||
        (TemplateKey == "Invoice" && Published && RemainingAmountJod == 0 && AmountJod > 0);
    public bool IsOverdue { get; set; }
    public DateTime? SmsNotifiedAtUtc { get; set; }
    public string TemplateKey { get; set; } = "";
    public Dictionary<string, string> Fields { get; set; } = new();
    public BillingProfileDto Branding { get; set; } = new();
    public bool CanDelete { get; set; }
    public bool Published { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? PublishedAtUtc { get; set; }
    public DateTime? EmailedAtUtc { get; set; }
}

/// <summary>Pre-existing, authorized client portal recipient of standalone forms.</summary>
public sealed record BillingRecipientDto(Guid Id, string FullName, string? Email);
