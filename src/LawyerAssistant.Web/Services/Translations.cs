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
        ["Nav.Users"] = ("Users", "المستخدمون"),

        // Common
        ["Common.Save"] = ("Save", "حفظ"),
        ["Common.Cancel"] = ("Cancel", "إلغاء"),
        ["Common.Close"] = ("Close", "إغلاق"),
        ["Common.Delete"] = ("Delete", "حذف"),
        ["Common.Edit"] = ("Edit", "تعديل"),
        ["Common.Add"] = ("Add", "إضافة"),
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
        ["Auth.CreateAccount"] = ("Create an account", "إنشاء حساب"),
        ["Auth.HaveAccount"] = ("Already have an account? Sign in", "لديك حساب؟ سجّل الدخول"),
        ["Auth.FullName"] = ("Full name", "الاسم الكامل"),
        ["Auth.ConfirmPassword"] = ("Confirm password", "تأكيد كلمة المرور"),
        ["Auth.PasswordMismatch"] = ("The passwords do not match.", "كلمتا المرور غير متطابقتين."),
        ["Auth.PasswordHint"] = ("At least 10 characters with upper and lower case letters, a number and a symbol.", "10 أحرف على الأقل مع أحرف كبيرة وصغيرة ورقم ورمز."),
        ["Auth.SignupDone"] = ("Account created. An administrator must approve it and assign your role before you can use the system.", "تم إنشاء الحساب. يجب أن يوافق المسؤول ويحدد صلاحيتك قبل أن تتمكن من استخدام النظام."),
        ["Auth.PendingTitle"] = ("Waiting for approval", "بانتظار الموافقة"),
        ["Auth.PendingText"] = ("Your account has been created but has no role yet. Please contact the administrator, then sign out and sign in again.", "تم إنشاء حسابك ولكن لم يتم تحديد صلاحية له بعد. يرجى التواصل مع المسؤول ثم تسجيل الخروج والدخول مجددًا."),

        // Roles
        ["Role.Admin"] = ("Administrator", "مدير النظام"),
        ["Role.Lawyer"] = ("Lawyer", "محامٍ"),
        ["Role.Client"] = ("Client", "عميل"),
        ["Role.None"] = ("Pending approval", "بانتظار الموافقة"),

        // Users
        ["Users.Title"] = ("Users", "المستخدمون"),
        ["Users.Add"] = ("Add user", "إضافة مستخدم"),
        ["Users.Role"] = ("Role", "الصلاحية"),
        ["Users.Active"] = ("Active", "نشط"),
        ["Users.Pending"] = ("Pending", "بانتظار الموافقة"),
        ["Users.Info"] = ("People create their own account on the Create an account page. New accounts appear here as Pending. Choose a role to approve them: Lawyer for staff, Client for the firm's clients. A role change applies after the user signs out and in again.", "ينشئ الأشخاص حساباتهم بأنفسهم من صفحة إنشاء حساب. تظهر الحسابات الجديدة هنا بحالة بانتظار الموافقة. اختر الصلاحية للموافقة: محامٍ للموظفين، وعميل لعملاء المكتب. يسري تغيير الصلاحية بعد أن يسجّل المستخدم الخروج والدخول مجددًا."),
        ["Users.RoleChanged"] = ("Role updated. The user must sign out and in again for it to apply.", "تم تحديث الصلاحية. يجب على المستخدم تسجيل الخروج والدخول ليسري التغيير."),
        ["Users.Created"] = ("User created.", "تم إنشاء المستخدم."),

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
        ["Case.Files"] = ("Files", "الملفات"),
        ["Case.ClientAccess"] = ("Client access", "وصول العميل"),
        ["Case.AddNote"] = ("Add note", "إضافة ملاحظة"),
        ["Case.NoteHint"] = ("Write a note...", "اكتب ملاحظة..."),
        ["Case.NoNotes"] = ("No notes yet.", "لا توجد ملاحظات بعد."),
        ["Case.DeleteConfirm"] = ("Delete this case?", "هل تريد حذف هذه القضية؟"),
        ["Case.DeleteNoteConfirm"] = ("Delete this note?", "هل تريد حذف هذه الملاحظة؟"),
        ["Case.SearchHint"] = ("Search cases...", "ابحث عن قضية..."),
        ["Case.ShareWithClient"] = ("Share with client", "مشاركة مع العميل"),
        ["Case.SharedWithClient"] = ("Shared with client", "مشارك مع العميل"),
        ["Case.Internal"] = ("Internal", "داخلي"),
        ["Case.AddClientUser"] = ("Give access", "منح الوصول"),
        ["Case.ClientEmailHint"] = ("Client account email", "البريد الإلكتروني لحساب العميل"),
        ["Case.ClientAccessHelp"] = ("The client must first create an account, and an admin must give it the Client role. Then add their email here: they will see this case and only the notes and files you choose to share.", "يجب أن ينشئ العميل حسابًا أولًا ثم يمنحه المسؤول صلاحية عميل. بعدها أضف بريده هنا ليرى هذه القضية والملاحظات والملفات التي تختار مشاركتها فقط."),
        ["Case.NoClientUsers"] = ("No client accounts have access yet.", "لا توجد حسابات عملاء لديها وصول بعد."),
        ["Case.Remove"] = ("Remove", "إزالة"),

        // Documents
        ["Doc.Upload"] = ("Upload file", "رفع ملف"),
        ["Doc.NewVersion"] = ("Upload new version", "رفع نسخة جديدة"),
        ["Doc.Title"] = ("Document title", "عنوان المستند"),
        ["Doc.NoFile"] = ("Please choose a file.", "الرجاء اختيار ملف."),
        ["Doc.TooLarge"] = ("The file is larger than 25 MB.", "حجم الملف أكبر من 25 ميغابايت."),
        ["Doc.Download"] = ("Download", "تنزيل"),
        ["Doc.Summarize"] = ("AI summary", "ملخص بالذكاء الاصطناعي"),
        ["Doc.Version"] = ("Version", "نسخة"),
        ["Doc.OlderVersions"] = ("Older versions", "النسخ السابقة"),
        ["Doc.NoDocs"] = ("No files yet.", "لا توجد ملفات بعد."),
        ["Doc.DeleteConfirm"] = ("Delete this document?", "هل تريد حذف هذا المستند؟"),
        ["Doc.Summarizing"] = ("Summarizing...", "جارٍ التلخيص..."),
        ["Doc.SummaryNote"] = ("AI draft for the lawyer to review. It is not legal advice.", "مسودة بالذكاء الاصطناعي لمراجعة المحامي. وليست استشارة قانونية."),
        ["Doc.Uploaded"] = ("File uploaded.", "تم رفع الملف."),
        ["Doc.SameTitleHint"] = ("Using an existing title adds a new version of that document.", "استخدام عنوان موجود يضيف نسخة جديدة من ذلك المستند."),
    };
}
