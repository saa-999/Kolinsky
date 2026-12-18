using System.ComponentModel;
using System.Windows;

namespace Kolinsky.Localization;

/// <summary>
/// Two-language text table (Arabic and English). XAML binds to it with
/// <c>{Binding [Key], Source={x:Static loc:Loc.Instance}}</c>.
/// </summary>
public sealed class Loc : INotifyPropertyChanged
{
    public static Loc Instance { get; } = new();

    private string _language = "ar";

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Language
    {
        get => _language;
        set
        {
            var v = value == "en" ? "en" : "ar";
            if (v == _language) return;
            _language = v;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Language)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FlowDirection)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsArabic)));
        }
    }

    public bool IsArabic => _language == "ar";

    public FlowDirection FlowDirection => IsArabic ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    public string this[string key] =>
        Table.TryGetValue(key, out var pair) ? (IsArabic ? pair.Ar : pair.En) : key;

    public string Format(string key, params object[] args) => string.Format(this[key], args);

    private static readonly Dictionary<string, (string En, string Ar)> Table = new()
    {
        ["AppTitle"] = ("Kolinsky — free AI images", "كولينسكي — صور بالذكاء الاصطناعي مجانًا"),
        ["AppName"] = ("Kolinsky", "كولينسكي"),
        ["Tagline"] = ("Free AI images", "صور بالذكاء الاصطناعي مجانًا"),
        ["Options"] = ("Options", "الخيارات"),
        ["Settings"] = ("Settings", "الإعدادات"),
        ["Updates"] = ("Updates", "التحديثات"),
        ["AutoUpdate"] = ("Check for updates automatically (once a day)", "دوّر على التحديثات تلقائيًا (مرة في اليوم)"),
        ["CheckNow"] = ("Check now", "افحص الحين"),
        ["CurrentVersion"] = ("You have version {0}", "عندك الإصدار {0}"),
        ["Upd_Checking"] = ("Checking…", "جاري الفحص…"),
        ["Upd_Latest"] = ("You have the latest version.", "عندك آخر إصدار."),
        ["Upd_Failed"] = ("Could not check for updates. Try again later.", "ما قدرت أفحص التحديثات. جرّب بعدين."),
        ["Upd_Available"] = ("Kolinsky {0} is available.", "كولينسكي {0} متوفر."),
        ["Upd_Now"] = ("Update now", "حدّث الحين"),
        ["Upd_WhatsNew"] = ("What's new", "وش الجديد"),
        ["Upd_Later"] = ("Later", "بعدين"),
        ["Upd_Downloading"] = ("Downloading the update… {0}%", "جاري تحميل التحديث… {0}%"),
        ["Upd_Restarting"] = ("Installing. Kolinsky will open again in a moment.", "جاري التثبيت. البرنامج بيفتح من جديد بعد شوي."),
        ["Upd_Error"] = ("The update failed: {0}", "التحديث ما نجح: {0}"),
        ["Upd_Manual"] = ("Kolinsky can't update itself here, so the download page is open.", "البرنامج ما يقدر يحدّث نفسه هنا، ففتحت لك صفحة التحميل."),
        ["Upd_WaitImage"] = ("Wait for the current image to finish, then update.", "انتظر لين تخلص الصورة الحالية، بعدين حدّث."),
        ["HistoryEmpty"] =("Images you make will appear here.", "الصور اللي تسويها بتظهر هنا."),
        ["ShortcutHint"] =("Ctrl + Enter to generate", "Ctrl + Enter للتوليد"),
        ["Prompt"] = ("What should the image show?", "وش تبي تكون الصورة؟"),
        ["PromptHint"] = ("English descriptions work best.", "الوصف بالإنجليزي يعطي أفضل نتيجة."),
        ["Negative"] = ("Things to avoid", "أشياء ما تبيها في الصورة"),
        ["Style"] = ("Style", "الستايل"),
        ["Resolution"] = ("Size", "المقاس"),
        ["Guidance"] = ("How closely to follow the text", "قد إيش يلتزم بالوصف"),
        ["Seed"] = ("Seed (same seed + same text = similar image)", "رقم البذرة (نفس الرقم ونفس الوصف = صورة متقاربة)"),
        ["RandomSeed"] = ("Random", "عشوائي"),
        ["RemoveBg"] = ("Transparent background", "خلفية شفافة"),
        ["Generate"] = ("Generate", "ولّد الصورة"),
        ["Cancel"] = ("Cancel", "إلغاء"),
        ["SaveAs"] = ("Save as…", "حفظ باسم…"),
        ["CopyImage"] = ("Copy image", "نسخ الصورة"),
        ["CopyLink"] = ("Copy link", "نسخ الرابط"),
        ["OpenFolder"] = ("Open folder", "فتح المجلد"),
        ["History"] = ("History", "السجل"),
        ["UseSettings"] = ("Use these settings", "استخدم نفس الإعدادات"),
        ["Delete"] = ("Delete", "حذف"),
        ["ClearHistory"] = ("Clear all", "مسح الكل"),
        ["ClearConfirm"] = ("Delete every image in the history?", "تبي تحذف كل الصور اللي في السجل؟"),
        ["ShowBrowser"] = ("Show browser", "إظهار المتصفح"),
        ["HideBrowser"] = ("Hide browser", "إخفاء المتصفح"),
        ["Mode"] = ("Connection", "طريقة الاتصال"),
        ["ModeEmbedded"] = ("Hidden frame", "إطار مخفي"),
        ["ModeDirect"] = ("Open the page directly (recommended)", "فتح الصفحة مباشرة (مستحسن)"),
        ["Language"] = ("العربية", "English"),
        ["EmptyPreview"] = ("Your image will show here.", "صورتك بتطلع هنا."),
        ["Status_Starting"] = ("Starting the hidden browser…", "جاري تشغيل المتصفح المخفي…"),
        ["Status_Ready"] = ("Ready.", "جاهز."),
        ["Status_Warmed"] = ("Connected to the image page.", "تم الاتصال بصفحة الصور."),
        ["Status_Generating"] = ("Making the image… ({0}s)", "جاري رسم الصورة… ({0} ث)"),
        ["Status_Downloading"] = ("Downloading the image…", "جاري تحميل الصورة…"),
        ["Status_Done"] = ("Done. Saved to history.", "تم. انحفظت في السجل."),
        ["Status_Failed"] = ("The page could not make the image: {0}", "الصفحة ما قدرت تسوي الصورة: {0}"),
        ["Status_TimedOut"] = ("No answer from the page. Open the browser to see what it shows, or try the other connection.", "ما جا رد من الصفحة. افتح المتصفح وشوف وش يطلع فيه، أو جرّب طريقة الاتصال الثانية."),
        ["Status_Cancelled"] = ("Cancelled.", "تم الإلغاء."),
        ["Status_Wait"] = ("Please wait {0}s before the next image.", "انتظر {0} ثانية قبل الصورة الجاية."),
        ["Status_HourCap"] = ("Hourly limit reached. Next image in {0} min.", "وصلت حد الساعة. الصورة الجاية بعد {0} دقيقة."),
        ["Status_CheckBrowser"] = ("Taking long. I opened the browser in case the page asks you to confirm you're human.", "طوّلت شوي. فتحت لك المتصفح، يمكن الصفحة تطلب منك تأكيد إنك إنسان."),
        ["Status_InitFailed"] = ("Could not start the browser. Make sure Microsoft Edge WebView2 Runtime is installed.", "ما قدرت أشغّل المتصفح. تأكد إن Microsoft Edge WebView2 Runtime مثبّت."),
        ["Status_Saved"] = ("Saved.", "انحفظت."),
        ["Status_Copied"] = ("Copied.", "تم النسخ."),
        ["Status_Error"] = ("Something went wrong: {0}", "صار خطأ: {0}"),
        ["Err_prompt_required"] = ("Write a description first.", "اكتب وصف للصورة أول."),
        ["Err_prompt_too_long"] = ("The description is too long.", "الوصف طويل مرة."),
        ["Err_bad_resolution"] = ("Pick a size from the list.", "اختر مقاس من القائمة."),
        ["Err_bad_guidance"] = ("Guidance must be between 1 and 30.", "قيمة الالتزام لازم تكون بين 1 و 30."),
        ["Err_bad_seed"] = ("The seed must be a positive whole number.", "رقم البذرة لازم يكون رقم صحيح موجب."),
        ["Disclaimer"] = ("Unofficial app. Images are made by a free community page on perchance.org, which can change or stop at any time.", "برنامج غير رسمي. الصور تتسوّى عن طريق صفحة مجانية على perchance.org، وممكن تتغير أو توقف في أي وقت."),
    };
}
