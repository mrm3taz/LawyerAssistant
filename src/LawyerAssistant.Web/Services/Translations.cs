namespace LawyerAssistant.Web.Services;

public static class Translations
{
    public static string Get(string key, string culture) =>
        Map.TryGetValue(key, out var v) ? (culture == "ar" ? v.Ar : v.En) : key;

    private static readonly Dictionary<string, (string En, string Ar)> Map = new()
    {
        // App
        ["App.Title"] = ("Lawyer Assistant", "مساعد المحامي"),
        ["App.Subtitle"] = ("Case and client management", "إدارة القضايا والعملاء"),

        // Navigation
        ["Nav.Dashboard"] = ("Dashboard", "لوحة التحكم"),
        ["Nav.Clients"] = ("Clients", "العملاء"),
        ["Nav.Cases"] = ("Cases", "القضايا"),

        // Common
        ["Common.Save"] = ("Save", "حفظ"),
        ["Common.Cancel"] = ("Cancel", "إلغاء"),
        ["Common.Delete"] = ("Delete", "حذف"),
        ["Common.Edit"] = ("Edit", "تعديل"),
        ["Common.Search"] = ("Search", "بحث"),
        ["Common.Loading"] = ("Loading...", "جارٍ التحميل..."),
        ["Common.Actions"] = ("Actions", "الإجراءات"),
        ["Common.All"] = ("All", "الكل"),
        ["Common.Back"] = ("Back", "رجوع"),
        ["Common.Created"] = ("Created", "تاريخ الإنشاء"),
        ["Common.Retry"] = ("Retry", "إعادة المحاولة"),
        ["Common.NoData"] = ("No data to show.", "لا توجد بيانات للعرض."),
        ["Common.ConfirmDelete"] = ("Confirm deletion", "تأكيد الحذف"),
        ["Common.Saved"] = ("Saved successfully.", "تم الحفظ بنجاح."),
        ["Common.Deleted"] = ("Deleted successfully.", "تم الحذف بنجاح."),
        ["Common.AccessDenied"] = ("You do not have permission to view this page.", "ليس لديك صلاحية لعرض هذه الصفحة."),
        ["Common.Error"] = ("Something went wrong.", "حدث خطأ غير متوقع."),
        ["Common.NotFound"] = ("This page could not be found.", "لم يتم العثور على الصفحة."),
        ["Common.RowsPerPage"] = ("Rows per page", "عدد الصفوف"),

        // Validation
        ["Validation.Required"] = ("This field is required.", "هذا الحقل مطلوب."),
        ["Validation.ChooseClient"] = ("Please choose a client.", "الرجاء اختيار العميل."),

        // Auth
        ["Auth.Login"] = ("Sign in", "تسجيل الدخول"),
        ["Auth.Email"] = ("Email", "البريد الإلكتروني"),
        ["Auth.Password"] = ("Password", "كلمة المرور"),
        ["Auth.SignIn"] = ("Sign in", "دخول"),
        ["Auth.Logout"] = ("Sign out", "تسجيل الخروج"),
        ["Auth.InvalidCredentials"] = ("Invalid email or password.", "البريد الإلكتروني أو كلمة المرور غير صحيحة."),
        ["Auth.Locked"] = ("Too many attempts. The account is locked for a few minutes.", "محاولات كثيرة. تم قفل الحساب لبضع دقائق."),
        ["Auth.Welcome"] = ("Welcome", "مرحبًا"),

        // Roles
        ["Role.Admin"] = ("Administrator", "مدير النظام"),
        ["Role.Lawyer"] = ("Lawyer", "محامٍ"),
        ["Role.Assistant"] = ("Assistant", "مساعد"),

        // Dashboard
        ["Dashboard.TotalClients"] = ("Total clients", "إجمالي العملاء"),
        ["Dashboard.TotalCases"] = ("Total cases", "إجمالي القضايا"),
        ["Dashboard.ActiveCases"] = ("Active cases", "القضايا النشطة"),
        ["Dashboard.Upcoming"] = ("Upcoming deadlines", "المواعيد النهائية القادمة"),
        ["Dashboard.ByStatus"] = ("Cases by status", "القضايا حسب الحالة"),
        ["Dashboard.Recent"] = ("Recent cases", "أحدث القضايا"),
        ["Dashboard.NoDeadlines"] = ("No upcoming deadlines.", "لا توجد مواعيد نهائية قادمة."),
        ["Dashboard.NoCases"] = ("No cases yet.", "لا توجد قضايا بعد."),
        ["Dashboard.ViewAll"] = ("View all", "عرض الكل"),
        ["Dashboard.Due"] = ("Due date", "تاريخ الاستحقاق"),
        ["Dashboard.Deadline"] = ("Deadline", "الموعد"),

        // Case status
        ["Status.Open"] = ("Open", "مفتوحة"),
        ["Status.InProgress"] = ("In progress", "قيد النظر"),
        ["Status.OnHold"] = ("On hold", "معلّقة"),
        ["Status.Won"] = ("Won", "مكسوبة"),
        ["Status.Lost"] = ("Lost", "خاسرة"),
        ["Status.Settled"] = ("Settled", "تمت التسوية"),
        ["Status.Closed"] = ("Closed", "مغلقة"),

        // Client type
        ["ClientType.Individual"] = ("Individual", "فرد"),
        ["ClientType.Company"] = ("Company", "شركة"),

        // Clients
        ["Client.Title"] = ("Clients", "العملاء"),
        ["Client.New"] = ("New client", "عميل جديد"),
        ["Client.Edit"] = ("Edit client", "تعديل العميل"),
        ["Client.FullName"] = ("Full name", "الاسم الكامل"),
        ["Client.Type"] = ("Type", "النوع"),
        ["Client.Email"] = ("Email", "البريد الإلكتروني"),
        ["Client.Phone"] = ("Phone", "الهاتف"),
        ["Client.NationalId"] = ("National ID", "الرقم الوطني"),
        ["Client.Cases"] = ("Cases", "القضايا"),
        ["Client.SearchHint"] = ("Search clients...", "ابحث عن عميل..."),
        ["Client.DeleteConfirm"] = ("Delete this client?", "هل تريد حذف هذا العميل؟"),
        ["Client.Info"] = ("Client information", "معلومات العميل"),

        // Cases
        ["Case.Title"] = ("Cases", "القضايا"),
        ["Case.New"] = ("New case", "قضية جديدة"),
        ["Case.Edit"] = ("Edit case", "تعديل القضية"),
        ["Case.Number"] = ("Case number", "رقم القضية"),
        ["Case.CaseTitle"] = ("Title", "العنوان"),
        ["Case.Client"] = ("Client", "العميل"),
        ["Case.Court"] = ("Court", "المحكمة"),
        ["Case.Description"] = ("Description", "الوصف"),
        ["Case.Status"] = ("Status", "الحالة"),
        ["Case.Lawyer"] = ("Responsible lawyer", "المحامي المسؤول"),
        ["Case.Overview"] = ("Overview", "نظرة عامة"),
        ["Case.Notes"] = ("Notes", "الملاحظات"),
        ["Case.AddNote"] = ("Add note", "إضافة ملاحظة"),
        ["Case.NoteHint"] = ("Write a note...", "اكتب ملاحظة..."),
        ["Case.NoNotes"] = ("No notes yet.", "لا توجد ملاحظات بعد."),
        ["Case.DeleteConfirm"] = ("Delete this case?", "هل تريد حذف هذه القضية؟"),
        ["Case.DeleteNoteConfirm"] = ("Delete this note?", "هل تريد حذف هذه الملاحظة؟"),
        ["Case.SearchHint"] = ("Search cases...", "ابحث عن قضية..."),
    };
}
