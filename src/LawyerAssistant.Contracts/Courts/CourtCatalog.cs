namespace LawyerAssistant.Contracts.Courts;

public record CourtTypeInfo(string Code, string En, string Ar);
public record GovernorateInfo(string Code, string En, string Ar);
public record CourtInfo(string Code, string TypeCode, string GovernorateCode, string En, string Ar);

public static class CourtTypes
{
    public const string Cassation = "Cassation";
    public const string Appeal = "Appeal";
    public const string FirstInstance = "FirstInstance";
    public const string Magistrates = "Magistrates";
    public const string TaxFirstInstance = "TaxFirstInstance";
    public const string TaxAppeal = "TaxAppeal";
    public const string CustomsFirstInstance = "CustomsFirstInstance";
    public const string CustomsAppeal = "CustomsAppeal";
    public const string MajorFelonies = "MajorFelonies";
    public const string JuvenileFirstInstance = "JuvenileFirstInstance";
    public const string JuvenileMagistrates = "JuvenileMagistrates";
    public const string LandSettlement = "LandSettlement";
    public const string StateProperties = "StateProperties";
}

public static class Gov
{
    public const string Amman = "Amman";
    public const string Zarqa = "Zarqa";
    public const string Balqa = "Balqa";
    public const string Madaba = "Madaba";
    public const string Irbid = "Irbid";
    public const string Mafraq = "Mafraq";
    public const string Jerash = "Jerash";
    public const string Ajloun = "Ajloun";
    public const string Karak = "Karak";
    public const string Tafileh = "Tafileh";
    public const string Maan = "Maan";
    public const string Aqaba = "Aqaba";
}

/// <summary>
/// Jordanian regular courts, based on the "Jordan Regular Courts: Types and Locations" guide
/// (Judicial Council and Ministry of Justice sources, 12 Oct 2026).
/// The guide lists locations by court type and region, not by governorate. The governorate of each
/// location was assigned here. Court names and premises can change, so confirm a venue with the
/// Ministry of Justice directory before relying on it.
/// </summary>
public static class CourtCatalog
{
    public static readonly IReadOnlyList<CourtTypeInfo> Types = new List<CourtTypeInfo>
    {
        new(CourtTypes.Cassation, "Court of Cassation", "محكمة التمييز"),
        new(CourtTypes.Appeal, "Court of Appeal", "محكمة الاستئناف"),
        new(CourtTypes.FirstInstance, "Court of First Instance", "محكمة البداية"),
        new(CourtTypes.Magistrates, "Magistrates' Court", "محكمة الصلح"),
        new(CourtTypes.TaxFirstInstance, "Tax Court of First Instance", "محكمة البداية الضريبية"),
        new(CourtTypes.TaxAppeal, "Tax Court of Appeal", "محكمة الاستئناف الضريبية"),
        new(CourtTypes.CustomsFirstInstance, "Customs Court of First Instance", "محكمة بداية الجمارك"),
        new(CourtTypes.CustomsAppeal, "Customs Court of Appeal", "محكمة استئناف الجمارك"),
        new(CourtTypes.MajorFelonies, "Major Felonies Court", "محكمة الجنايات الكبرى"),
        new(CourtTypes.JuvenileFirstInstance, "Juvenile Court of First Instance", "محكمة بداية الأحداث"),
        new(CourtTypes.JuvenileMagistrates, "Juvenile Magistrates' Court", "محكمة صلح الأحداث"),
        new(CourtTypes.LandSettlement, "Land and Water Settlement Court", "محكمة تسوية الأراضي والمياه"),
        new(CourtTypes.StateProperties, "State Properties Court", "محكمة أملاك الدولة"),
    };

    public static readonly IReadOnlyList<GovernorateInfo> Governorates = new List<GovernorateInfo>
    {
        new(Gov.Amman, "Amman", "عمّان"),
        new(Gov.Zarqa, "Zarqa", "الزرقاء"),
        new(Gov.Balqa, "Balqa", "البلقاء"),
        new(Gov.Madaba, "Madaba", "مادبا"),
        new(Gov.Irbid, "Irbid", "إربد"),
        new(Gov.Mafraq, "Mafraq", "المفرق"),
        new(Gov.Jerash, "Jerash", "جرش"),
        new(Gov.Ajloun, "Ajloun", "عجلون"),
        new(Gov.Karak, "Karak", "الكرك"),
        new(Gov.Tafileh, "Tafileh", "الطفيلة"),
        new(Gov.Maan, "Ma'an", "معان"),
        new(Gov.Aqaba, "Aqaba", "العقبة"),
    };

    public static readonly IReadOnlyList<CourtInfo> Courts = new List<CourtInfo>
    {
        // ---- Court of Cassation ----
        Make("CAS-AMM", CourtTypes.Cassation, Gov.Amman, "Court of Cassation", "محكمة التمييز"),

        // ---- Courts of Appeal ----
        Make("APP-AMM", CourtTypes.Appeal, Gov.Amman, "Amman Court of Appeal", "محكمة استئناف عمّان"),
        Make("APP-IRB", CourtTypes.Appeal, Gov.Irbid, "Irbid Court of Appeal", "محكمة استئناف إربد"),
        Make("APP-MAA", CourtTypes.Appeal, Gov.Maan, "Ma'an Court of Appeal", "محكمة استئناف معان"),

        // ---- Courts of First Instance ----
        Make("FI-AMM", CourtTypes.FirstInstance, Gov.Amman, "Amman Court of First Instance (Abdali)", "محكمة بداية عمّان - العبدلي"),
        Make("FI-AMM-N", CourtTypes.FirstInstance, Gov.Amman, "North Amman Court of First Instance (University District / Queen Rania St.)", "محكمة بداية شمال عمّان - منطقة الجامعة / شارع الملكة رانيا"),
        Make("FI-AMM-S", CourtTypes.FirstInstance, Gov.Amman, "South Amman Court of First Instance (Qweismeh / Um al-Hiran)", "محكمة بداية جنوب عمّان - القويسمة / أم الحيران"),
        Make("FI-AMM-W", CourtTypes.FirstInstance, Gov.Amman, "West Amman Court of First Instance (Wadi Al-Seer)", "محكمة بداية غرب عمّان - وادي السير"),
        Make("FI-AMM-E", CourtTypes.FirstInstance, Gov.Amman, "East Amman Court of First Instance (Marka)", "محكمة بداية شرق عمّان - ماركا"),
        Make("FI-ZAR", CourtTypes.FirstInstance, Gov.Zarqa, "Zarqa Court of First Instance (Madinat Al-Sharq)", "محكمة بداية الزرقاء - مدينة الشرق"),
        Make("FI-RUS", CourtTypes.FirstInstance, Gov.Zarqa, "Russeifa Court of First Instance", "محكمة بداية الرصيفة"),
        Make("FI-SAL", CourtTypes.FirstInstance, Gov.Balqa, "Salt Court of First Instance", "محكمة بداية السلط"),
        Make("FI-MAD", CourtTypes.FirstInstance, Gov.Madaba, "Madaba Court of First Instance", "محكمة بداية مادبا"),
        Make("FI-IRB", CourtTypes.FirstInstance, Gov.Irbid, "Irbid Court of First Instance", "محكمة بداية إربد"),
        Make("FI-RAM", CourtTypes.FirstInstance, Gov.Irbid, "Ramtha Court of First Instance", "محكمة بداية الرمثا"),
        Make("FI-MAF", CourtTypes.FirstInstance, Gov.Mafraq, "Mafraq Court of First Instance", "محكمة بداية المفرق"),
        Make("FI-JER", CourtTypes.FirstInstance, Gov.Jerash, "Jerash Court of First Instance", "محكمة بداية جرش"),
        Make("FI-AJL", CourtTypes.FirstInstance, Gov.Ajloun, "Ajloun Court of First Instance", "محكمة بداية عجلون"),
        Make("FI-KAR", CourtTypes.FirstInstance, Gov.Karak, "Karak Court of First Instance", "محكمة بداية الكرك"),
        Make("FI-TAF", CourtTypes.FirstInstance, Gov.Tafileh, "Tafileh Court of First Instance", "محكمة بداية الطفيلة"),
        Make("FI-MAA", CourtTypes.FirstInstance, Gov.Maan, "Ma'an Court of First Instance", "محكمة بداية معان"),
        Make("FI-AQA", CourtTypes.FirstInstance, Gov.Aqaba, "Aqaba Court of First Instance", "محكمة بداية العقبة"),

        // ---- Magistrates' Courts: central region ----
        Make("M-AMM", CourtTypes.Magistrates, Gov.Amman, "Amman Magistrates' Court", "محكمة صلح عمّان"),
        Make("M-AMM-N", CourtTypes.Magistrates, Gov.Amman, "North Amman Magistrates' Court", "محكمة صلح شمال عمّان"),
        Make("M-AMM-S", CourtTypes.Magistrates, Gov.Amman, "South Amman Magistrates' Court", "محكمة صلح جنوب عمّان"),
        Make("M-AMM-E", CourtTypes.Magistrates, Gov.Amman, "East Amman Magistrates' Court", "محكمة صلح شرق عمّان"),
        Make("M-AMM-W", CourtTypes.Magistrates, Gov.Amman, "West Amman Magistrates' Court", "محكمة صلح غرب عمّان"),
        Make("M-NAOUR", CourtTypes.Magistrates, Gov.Amman, "Naour Magistrates' Court", "محكمة صلح ناعور"),
        Make("M-MUWAQQAR", CourtTypes.Magistrates, Gov.Amman, "Muwaqqar Magistrates' Court", "محكمة صلح الموقر"),
        Make("M-SAHAB", CourtTypes.Magistrates, Gov.Amman, "Sahab Magistrates' Court", "محكمة صلح سحاب"),
        Make("M-JIZA", CourtTypes.Magistrates, Gov.Amman, "Al-Jiza Magistrates' Court", "محكمة صلح الجيزة"),
        Make("M-ZARQA", CourtTypes.Magistrates, Gov.Zarqa, "Zarqa Magistrates' Court", "محكمة صلح الزرقاء"),
        Make("M-RUSEIFA", CourtTypes.Magistrates, Gov.Zarqa, "Russeifa Magistrates' Court", "محكمة صلح الرصيفة"),
        Make("M-AZRAQ", CourtTypes.Magistrates, Gov.Zarqa, "Azraq Magistrates' Court", "محكمة صلح الأزرق"),
        Make("M-MADABA", CourtTypes.Magistrates, Gov.Madaba, "Madaba Magistrates' Court", "محكمة صلح مادبا"),
        Make("M-DHIBAN", CourtTypes.Magistrates, Gov.Madaba, "Dhiban Magistrates' Court", "محكمة صلح ذيبان"),
        Make("M-SALT", CourtTypes.Magistrates, Gov.Balqa, "Salt Magistrates' Court", "محكمة صلح السلط"),
        Make("M-AINBASHA", CourtTypes.Magistrates, Gov.Balqa, "Ain Al-Basha Magistrates' Court", "محكمة صلح عين الباشا"),
        Make("M-DEIRALLA", CourtTypes.Magistrates, Gov.Balqa, "Deir Alla Magistrates' Court", "محكمة صلح دير علا"),
        Make("M-SHUNA-S", CourtTypes.Magistrates, Gov.Balqa, "South Shuna Magistrates' Court", "محكمة صلح الشونة الجنوبية"),

        // ---- Magistrates' Courts: northern region ----
        Make("M-MAFRAQ", CourtTypes.Magistrates, Gov.Mafraq, "Mafraq Magistrates' Court", "محكمة صلح المفرق"),
        Make("M-BADIA-N", CourtTypes.Magistrates, Gov.Mafraq, "Northern Badia Magistrates' Court", "محكمة صلح البادية الشمالية"),
        Make("M-RUWAISHED", CourtTypes.Magistrates, Gov.Mafraq, "Ruwaished Magistrates' Court", "محكمة صلح الرويشد"),
        Make("M-AJLOUN", CourtTypes.Magistrates, Gov.Ajloun, "Ajloun Magistrates' Court", "محكمة صلح عجلون"),
        Make("M-RAMTHA", CourtTypes.Magistrates, Gov.Irbid, "Ramtha Magistrates' Court", "محكمة صلح الرمثا"),
        Make("M-JERASH", CourtTypes.Magistrates, Gov.Jerash, "Jerash Magistrates' Court", "محكمة صلح جرش"),
        Make("M-IRBID", CourtTypes.Magistrates, Gov.Irbid, "Irbid Magistrates' Court", "محكمة صلح إربد"),
        Make("M-KOURA", CourtTypes.Magistrates, Gov.Irbid, "Koura Magistrates' Court", "محكمة صلح الكورة"),
        Make("M-BANIOBEID", CourtTypes.Magistrates, Gov.Irbid, "Bani Obeid Magistrates' Court", "محكمة صلح بني عبيد"),
        Make("M-TAIBAH", CourtTypes.Magistrates, Gov.Irbid, "Taibah Magistrates' Court", "محكمة صلح الطيبة"),
        Make("M-MAZAR-N", CourtTypes.Magistrates, Gov.Irbid, "Northern Mazar Magistrates' Court", "محكمة صلح المزار الشمالي"),
        Make("M-WASATIYYA", CourtTypes.Magistrates, Gov.Irbid, "Al-Wasatiyya Magistrates' Court", "محكمة صلح الوسطية"),
        Make("M-JV-N", CourtTypes.Magistrates, Gov.Irbid, "Northern Jordan Valley Magistrates' Court", "محكمة صلح الأغوار الشمالية"),
        Make("M-BANIKINANA", CourtTypes.Magistrates, Gov.Irbid, "Bani Kinana Magistrates' Court", "محكمة صلح بني كنانة"),

        // ---- Magistrates' Courts: southern region ----
        Make("M-KARAK", CourtTypes.Magistrates, Gov.Karak, "Karak Magistrates' Court", "محكمة صلح الكرك"),
        Make("M-MAZAR-S", CourtTypes.Magistrates, Gov.Karak, "Southern Mazar Magistrates' Court", "محكمة صلح المزار الجنوبي"),
        Make("M-GHORSAFI", CourtTypes.Magistrates, Gov.Karak, "Ghor Al-Safi Magistrates' Court", "محكمة صلح غور الصافي"),
        Make("M-FUQOU", CourtTypes.Magistrates, Gov.Karak, "Fuqou Magistrates' Court", "محكمة صلح فقوع"),
        Make("M-QASR", CourtTypes.Magistrates, Gov.Karak, "Al-Qasr Magistrates' Court", "محكمة صلح القصر"),
        Make("M-AYY", CourtTypes.Magistrates, Gov.Karak, "Ayy Magistrates' Court", "محكمة صلح عي"),
        Make("M-AQABA", CourtTypes.Magistrates, Gov.Aqaba, "Aqaba Magistrates' Court", "محكمة صلح العقبة"),
        Make("M-QUWEIRA", CourtTypes.Magistrates, Gov.Aqaba, "Al-Quweira Magistrates' Court", "محكمة صلح القويرة"),
        Make("M-TAFILEH", CourtTypes.Magistrates, Gov.Tafileh, "Tafileh Magistrates' Court", "محكمة صلح الطفيلة"),
        Make("M-BUSAYRA", CourtTypes.Magistrates, Gov.Tafileh, "Busayra Magistrates' Court", "محكمة صلح بصيرا"),
        Make("M-HASA", CourtTypes.Magistrates, Gov.Tafileh, "Al-Hasa Magistrates' Court", "محكمة صلح الحسا"),
        Make("M-MAAN", CourtTypes.Magistrates, Gov.Maan, "Ma'an Magistrates' Court", "محكمة صلح معان"),
        Make("M-HUSSEINIYA", CourtTypes.Magistrates, Gov.Maan, "Al-Husseiniya Magistrates' Court", "محكمة صلح الحسينية"),
        Make("M-PETRA", CourtTypes.Magistrates, Gov.Maan, "Petra / Wadi Musa Magistrates' Court", "محكمة صلح البتراء / وادي موسى"),
        Make("M-SHOBAK", CourtTypes.Magistrates, Gov.Maan, "Shobak Magistrates' Court", "محكمة صلح الشوبك"),
        Make("M-JAFR", CourtTypes.Magistrates, Gov.Maan, "Al-Jafr Magistrates' Court", "محكمة صلح الجفر"),

        // ---- Tax courts ----
        Make("TAX-FI-AMM", CourtTypes.TaxFirstInstance, Gov.Amman, "Tax Court of First Instance (Amman)", "محكمة البداية الضريبية - عمّان"),
        Make("TAX-FI-AQA", CourtTypes.TaxFirstInstance, Gov.Aqaba, "Aqaba Economic Zone Tax Court of First Instance (confirm current name)", "محكمة بداية ضريبة العقبة الاقتصادية (تحقق من المسمى الحالي)"),
        Make("TAX-APP-AMM", CourtTypes.TaxAppeal, Gov.Amman, "Tax Court of Appeal (Amman)", "محكمة الاستئناف الضريبية - عمّان"),

        // ---- Customs courts ----
        Make("CUS-FI-AMM", CourtTypes.CustomsFirstInstance, Gov.Amman, "Customs Court of First Instance (Amman)", "محكمة بداية الجمارك - عمّان"),
        Make("CUS-FI-AQA", CourtTypes.CustomsFirstInstance, Gov.Aqaba, "Aqaba Special Economic Zone Customs Court of First Instance", "محكمة بداية جمارك منطقة العقبة الاقتصادية الخاصة"),
        Make("CUS-APP-AMM", CourtTypes.CustomsAppeal, Gov.Amman, "Customs Court of Appeal (Amman)", "محكمة استئناف الجمارك - عمّان"),
        Make("CUS-APP-AQA", CourtTypes.CustomsAppeal, Gov.Aqaba, "Aqaba Special Economic Zone Customs Court of Appeal", "محكمة استئناف جمارك منطقة العقبة الاقتصادية الخاصة"),

        // ---- Major felonies ----
        Make("MFC-AMM", CourtTypes.MajorFelonies, Gov.Amman, "Major Felonies Court (Juwaideh, Amman)", "محكمة الجنايات الكبرى - الجويدة، عمّان"),

        // ---- Juvenile courts ----
        Make("JUV-FI-AMM", CourtTypes.JuvenileFirstInstance, Gov.Amman, "Juvenile Court of First Instance (Amman)", "محكمة بداية الأحداث - عمّان"),
        Make("JUV-FI-ZAR", CourtTypes.JuvenileFirstInstance, Gov.Zarqa, "Zarqa Juvenile Court of First Instance (confirm current venue)", "محكمة بداية أحداث الزرقاء (تحقق من المقر الحالي)"),
        Make("JUV-M-AMM", CourtTypes.JuvenileMagistrates, Gov.Amman, "Amman Juvenile Magistrates' Court", "محكمة صلح أحداث عمّان"),
        Make("JUV-M-ZAR", CourtTypes.JuvenileMagistrates, Gov.Zarqa, "Zarqa Juvenile Magistrates' Court", "محكمة صلح أحداث الزرقاء"),
        Make("JUV-M-IRB", CourtTypes.JuvenileMagistrates, Gov.Irbid, "Irbid Juvenile Magistrates' Court", "محكمة صلح أحداث إربد"),
        Make("JUV-M-MAF", CourtTypes.JuvenileMagistrates, Gov.Mafraq, "Mafraq Juvenile Magistrates' Court", "محكمة صلح أحداث المفرق"),
        Make("JUV-M-SAL", CourtTypes.JuvenileMagistrates, Gov.Balqa, "Salt Juvenile Magistrates' Court", "محكمة صلح أحداث السلط"),
        Make("JUV-M-KAR", CourtTypes.JuvenileMagistrates, Gov.Karak, "Karak Juvenile Magistrates' Court", "محكمة صلح أحداث الكرك"),
        Make("JUV-M-MAD", CourtTypes.JuvenileMagistrates, Gov.Madaba, "Madaba Juvenile Magistrates' Court", "محكمة صلح أحداث مادبا"),
        Make("JUV-M-JER", CourtTypes.JuvenileMagistrates, Gov.Jerash, "Jerash Juvenile Magistrates' Court", "محكمة صلح أحداث جرش"),
        Make("JUV-M-AJL", CourtTypes.JuvenileMagistrates, Gov.Ajloun, "Ajloun Juvenile Magistrates' Court", "محكمة صلح أحداث عجلون"),
        Make("JUV-M-TAF", CourtTypes.JuvenileMagistrates, Gov.Tafileh, "Tafileh Juvenile Magistrates' Court", "محكمة صلح أحداث الطفيلة"),
        Make("JUV-M-MAA", CourtTypes.JuvenileMagistrates, Gov.Maan, "Ma'an Juvenile Magistrates' Court", "محكمة صلح أحداث معان"),

        // ---- Other specialist courts ----
        Make("LAND-AMM", CourtTypes.LandSettlement, Gov.Amman, "Land and Water Settlement Court (Amman)", "محكمة تسوية الأراضي والمياه - عمّان"),
        Make("STATE-AMM", CourtTypes.StateProperties, Gov.Amman, "State Properties Court (Amman)", "محكمة أملاك الدولة - عمّان"),
    };

    private static CourtInfo Make(string code, string type, string governorate, string en, string ar) =>
        new(code, type, governorate, en, ar);

    public static CourtInfo? FindCourt(string? code) =>
        string.IsNullOrWhiteSpace(code) ? null : Courts.FirstOrDefault(c => c.Code == code);

    /// <summary>Governorates that have at least one court of the given type.</summary>
    public static IEnumerable<GovernorateInfo> GovernoratesFor(string? typeCode)
    {
        var codes = Courts.Where(c => c.TypeCode == typeCode).Select(c => c.GovernorateCode).ToHashSet();
        return Governorates.Where(g => codes.Contains(g.Code));
    }

    public static IEnumerable<CourtInfo> CourtsFor(string? typeCode, string? governorateCode) =>
        Courts.Where(c => c.TypeCode == typeCode && c.GovernorateCode == governorateCode);

    /// <summary>True when the three codes exist and belong together.</summary>
    public static bool IsValid(string? typeCode, string? governorateCode, string? courtCode) =>
        FindCourt(courtCode) is { } c && c.TypeCode == typeCode && c.GovernorateCode == governorateCode;
}
