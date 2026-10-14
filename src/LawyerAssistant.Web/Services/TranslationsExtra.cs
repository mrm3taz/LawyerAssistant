namespace LawyerAssistant.Web.Services;

/// <summary>Texts added after the first version. These override Translations if a key exists in both.</summary>
public static class TranslationsExtra
{
    public static string? TryGet(string key, string culture) =>
        Map.TryGetValue(key, out var v) ? (culture == "ar" ? v.Ar : v.En) : null;

    private static readonly Dictionary<string, (string En, string Ar)> Map = new()
    {
        // User menu, profile, settings
        ["Menu.Profile"] = ("Profile", "الملف الشخصي"),
        ["Menu.Settings"] = ("Settings", "الإعدادات"),
        ["Profile.Title"] = ("My profile", "ملفي الشخصي"),
        ["Profile.Info"] = ("Personal information", "المعلومات الشخصية"),
        ["Profile.Phone"] = ("Phone", "رقم الهاتف"),
        ["Profile.Role"] = ("Role", "الصلاحية"),
        ["Profile.Saved"] = ("Profile updated.", "تم تحديث الملف الشخصي."),
        ["Profile.Password"] = ("Change password", "تغيير كلمة المرور"),
        ["Profile.CurrentPassword"] = ("Current password", "كلمة المرور الحالية"),
        ["Profile.NewPassword"] = ("New password", "كلمة المرور الجديدة"),
        ["Profile.PasswordChanged"] = ("Password changed.", "تم تغيير كلمة المرور."),
        ["Settings.Title"] = ("Settings", "الإعدادات"),
        ["Settings.Language"] = ("Language", "اللغة"),
        ["Settings.Session"] = ("Session", "الجلسة"),
        ["Settings.SessionExpires"] = ("Your session expires at", "تنتهي جلستك في"),

        // Case number and court
        ["Case.NumberOnly"] = ("Number", "الرقم"),
        ["Case.Year"] = ("Year", "السنة"),
        ["Case.NumberFormatHint"] = ("Written as number/year, for example 220/2025.", "تُكتب بصيغة الرقم/السنة، مثال: 220/2025."),
        ["Case.InvalidNumber"] = ("Enter the case number (digits only) and a 4-digit year, for example 220/2025.", "أدخل رقم القضية (أرقام فقط) وسنة من 4 أرقام، مثال: 220/2025."),
        ["Case.CourtType"] = ("Court type", "نوع المحكمة"),
        ["Case.Governorate"] = ("Governorate", "المحافظة"),
        ["Case.Court"] = ("Court", "المحكمة"),
        ["Case.ChooseCourt"] = ("Please choose the court type, the governorate and the court.", "الرجاء اختيار نوع المحكمة والمحافظة والمحكمة."),
        ["Case.CourtHint"] = ("Court names follow the Ministry of Justice directory. Confirm the current venue before visiting.", "أسماء المحاكم وفق دليل وزارة العدل. تحقق من المقر الحالي قبل المراجعة."),
        ["Case.LegacyCourt"] = ("Court (previous entry)", "المحكمة (إدخال سابق)"),

        // Lawyer access
        ["Case.LawyerAccess"] = ("Lawyer access", "وصول المحامين"),
        ["Case.LawyerAccessHelp"] = ("The responsible lawyer owns this case and is the only lawyer who sees it. Invite another lawyer so they can also view and edit it. Only the responsible lawyer or an admin can add or remove lawyers.", "المحامي المسؤول هو مالك القضية وهو المحامي الوحيد الذي يراها. ادعُ محاميًا آخر ليتمكن من عرضها وتعديلها أيضًا. يمكن للمحامي المسؤول أو المسؤول العام فقط إضافة المحامين أو إزالتهم."),
        ["Case.ChooseLawyer"] = ("Choose a lawyer", "اختر محاميًا"),
        ["Case.AddLawyer"] = ("Give access", "منح الوصول"),
        ["Case.NoLawyerUsers"] = ("No other lawyers have access.", "لا يوجد محامون آخرون لديهم وصول."),
        ["Case.Owner"] = ("Owner", "المالك"),
    };
}
