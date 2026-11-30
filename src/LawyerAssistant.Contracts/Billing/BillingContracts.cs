namespace LawyerAssistant.Contracts.Billing;

public sealed record BillingField(string Key, string En, string Ar, bool Required = false, string Kind = "text");
public sealed record BillingTemplate(string Key, string Prefix, string En, string Ar, IReadOnlyList<BillingField> Fields);

/// <summary>One template catalog shared by the API validator and the Blazor editor.</summary>
public static class BillingTemplates
{
    public static readonly IReadOnlyList<BillingTemplate> All = new[]
    {
        new BillingTemplate("CashReceipt", "CR", "Cash receipt", "سند قبض", new [] {
            new BillingField("receivedFrom", "Received from", "وصلني من", true),
            new BillingField("amount", "Amount (JOD)", "المبلغ (دينار أردني)", true, "money"),
            new BillingField("amountWords", "Amount in words", "المبلغ كتابة"),
            new BillingField("purpose", "For", "وذلك عن", true, "multiline"),
            new BillingField("paymentMethod", "Payment method", "طريقة الدفع", true),
            new BillingField("chequeNumber", "Cheque / transfer reference", "رقم الشيك / الحوالة"),
            new BillingField("bank", "Bank", "البنك"),
            new BillingField("receivedBy", "Recipient / signature", "اسم وتوقيع المستلم", true)
        }),
        new BillingTemplate("Invoice", "INV", "Legal services invoice", "فاتورة أتعاب خدمات قانونية", new [] {
            new BillingField("service", "Legal services provided", "الخدمات القانونية المقدمة", true, "multiline"),
            new BillingField("amount", "Fees (JOD)", "الأتعاب (دينار أردني)", true, "money"),
            new BillingField("tax", "Tax (JOD, if applicable)", "الضريبة (دينار أردني إن وجدت)", false, "money"),
            new BillingField("dueDate", "Payment due date (YYYY-MM-DD)", "تاريخ الاستحقاق (YYYY-MM-DD)", true, "date"),
            new BillingField("paymentInstructions", "Payment instructions", "تعليمات الدفع", false, "multiline")
        }),
        new BillingTemplate("PaymentVoucher", "PV", "Payment voucher", "سند صرف", new [] {
            new BillingField("paidTo", "Paid to", "صُرف إلى", true),
            new BillingField("amount", "Amount (JOD)", "المبلغ (دينار أردني)", true, "money"),
            new BillingField("purpose", "Reason for payment", "سبب الصرف", true, "multiline"),
            new BillingField("paymentMethod", "Payment method", "طريقة الدفع", true),
            new BillingField("reference", "Transfer / cheque number", "رقم التحويل / الشيك"),
            new BillingField("approvedBy", "Approved by", "الموافقة والتوقيع")
        }),
        new BillingTemplate("LeaseAgreement", "LA", "Lease agreement", "عقد إيجار", new [] {
            new BillingField("landlord", "Landlord name and ID", "اسم المؤجر ورقمه الوطني", true),
            new BillingField("tenant", "Tenant name and ID", "اسم المستأجر ورقمه الوطني", true),
            new BillingField("property", "Property address and description", "عنوان ووصف العقار", true, "multiline"),
            new BillingField("startDate", "Lease start date", "تاريخ بدء الإيجار", true, "date"),
            new BillingField("endDate", "Lease end date", "تاريخ انتهاء الإيجار", true, "date"),
            new BillingField("rent", "Rent amount (JOD)", "الأجرة (دينار أردني)", true, "money"),
            new BillingField("deposit", "Security deposit (JOD)", "التأمين (دينار أردني)", false, "money"),
            new BillingField("terms", "Additional negotiated terms", "الشروط المتفق عليها", true, "multiline")
        }),
        new BillingTemplate("LegalServices", "LS", "Legal services agreement", "اتفاقية خدمات قانونية", new [] {
            new BillingField("party", "Client / contracting party", "الموكل / الطرف المتعاقد", true),
            new BillingField("scope", "Scope of representation", "نطاق التمثيل القانوني", true, "multiline"),
            new BillingField("fees", "Agreed fee (JOD)", "الأتعاب المتفق عليها (دينار أردني)", true, "money"),
            new BillingField("paymentTerms", "Payment schedule", "جدول سداد الأتعاب", true, "multiline"),
            new BillingField("effectiveDate", "Effective date (YYYY-MM-DD)", "تاريخ السريان (YYYY-MM-DD)", true, "date"),
            new BillingField("terms", "Additional terms", "الشروط الإضافية", true, "multiline")
        }),
        new BillingTemplate("LegalNotice", "LN", "Legal notice", "إنذار عدلي / إشعار قانوني", new [] {
            new BillingField("recipient", "Addressee", "المنذر إليه", true),
            new BillingField("address", "Addressee address", "عنوان المنذر إليه", true),
            new BillingField("subject", "Subject", "الموضوع", true),
            new BillingField("body", "Notice text", "نص الإنذار", true, "multiline"),
            new BillingField("deadline", "Response deadline (YYYY-MM-DD)", "مهلة الرد (YYYY-MM-DD)", false, "date"),
            new BillingField("signature", "Issuing lawyer / signature", "المحامي المُنذر / التوقيع", true)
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

public sealed record BillingSaveRequest(Guid CaseId, string TemplateKey, Dictionary<string, string> Fields, Guid? TenantId = null, Guid? LessorClientId = null);
public sealed class BillingFormDto
{
    public Guid Id { get; set; }
    public Guid CaseId { get; set; }
    public Guid? TenantId { get; set; }
    public string TenantName { get; set; } = "";
    public Guid? LessorClientId { get; set; }
    public string CaseNumber { get; set; } = "";
    public string ClientName { get; set; } = "";
    public string Number { get; set; } = "";
    public string TemplateKey { get; set; } = "";
    public Dictionary<string, string> Fields { get; set; } = new();
    public BillingProfileDto Branding { get; set; } = new();
    public bool CanDelete { get; set; }
    public bool Published { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? PublishedAtUtc { get; set; }
    public DateTime? EmailedAtUtc { get; set; }
}
