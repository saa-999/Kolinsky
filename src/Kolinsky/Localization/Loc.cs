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
        ["GitHubStar"] = ("Give us a star on GitHub", "ادعمنا بنجمة على GitHub"),
        ["GitHubStarHint"] = ("Open the Kolinsky repository to leave a star.", "افتح مستودع كولينسكي لإضافة نجمة."),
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
        ["Upd_CopyFailed"] = ("The last update couldn't replace Kolinsky's files, so this is still the old version. Close any program that uses files in the Kolinsky folder and update again.",
                              "التحديث الأخير ما قدر يستبدل ملفات كولينسكي، فهذي لسا النسخة القديمة. سكّر أي برنامج يستخدم ملفات مجلد كولينسكي وحدّث مرة ثانية."),

        ["Mcp_Title"] = ("AI apps (MCP)", "تطبيقات الذكاء الاصطناعي (MCP)"),
        ["Mcp_About"] = ("Lets apps like Claude Desktop, VS Code and ChatGPT Desktop make images with Kolinsky. They follow the same limits as this window.",
                         "يخلي تطبيقات مثل Claude Desktop و VS Code و ChatGPT Desktop تسوي صور بكولينسكي. تمشي على نفس حدود هالنافذة."),
        ["Mcp_Enable"] = ("Let AI apps use Kolinsky", "اسمح لتطبيقات الذكاء الاصطناعي تستخدم كولينسكي"),
        ["Mcp_CopyHint"] = ("Copy the setup, paste it into the app's MCP settings, then restart that app.",
                            "انسخ الإعداد، الصقه في إعدادات MCP حق التطبيق، وبعدين أعد تشغيله."),
        ["Mcp_CopyClaude"] = ("Copy for Claude Desktop", "نسخ لـ Claude Desktop"),
        ["Mcp_CopyVsCode"] = ("Copy for VS Code", "نسخ لـ VS Code"),
        ["Mcp_SetupChatGpt"] = ("Set up ChatGPT Desktop", "إعداد ChatGPT Desktop"),
        ["Mcp_CopiedChatGpt"] = ("Setup prepared. Run the copied command in PowerShell with Codex CLI installed, then restart ChatGPT Desktop. In Plugins, choose Kolinsky (local) and install Kolinsky. Use a local chat on this PC.",
                                "الإعداد جاهز. شغّل الأمر المنسوخ في PowerShell مع تثبيت Codex CLI، ثم أعد تشغيل ChatGPT Desktop. من Plugins اختر Kolinsky (local) وثبّت Kolinsky، واستخدم محادثة محلية على هذا الجهاز."),
        ["Mcp_ChatGptSetupFailed"] = ("Could not prepare the ChatGPT plugin files. Check your folder permissions and try again.",
                                     "ما قدرت أجهّز ملفات إضافة ChatGPT. تأكد من صلاحيات المجلد وجرّب مرة ثانية."),
        ["Mcp_CopiedClaude"] = ("Copied. In Claude Desktop open Settings, Developer, Edit Config, paste it into claude_desktop_config.json, and restart Claude Desktop.",
                                "تم النسخ. في Claude Desktop افتح Settings ثم Developer ثم Edit Config، الصقه في claude_desktop_config.json، وأعد تشغيل Claude Desktop."),
        ["Mcp_CopiedVsCode"] = ("Copied. Paste it into .vscode/mcp.json in your project, or run \"MCP: Open User Configuration\" in VS Code.",
                                "تم النسخ. الصقه في ‎.vscode/mcp.json داخل مشروعك، أو شغّل \"MCP: Open User Configuration\" في VS Code."),
        ["Mcp_ClipboardBusy"] = ("Another program is using the clipboard. Try again.", "برنامج ثاني ماسك الحافظة. جرّب مرة ثانية."),
        ["Mcp_On"] = ("On. AI apps can make images while Kolinsky is open, and can open it when it's closed.",
                      "شغّال. تطبيقات الذكاء الاصطناعي تقدر تسوي صور وكولينسكي مفتوح، وتقدر تفتحه إذا كان مسكّر."),
        ["Mcp_OtherWindow"] = ("Another Kolinsky window is already serving AI apps.", "فيه نافذة كولينسكي ثانية تخدم تطبيقات الذكاء الاصطناعي."),
        ["Mcp_ExeMissing"] = ("Kolinsky.Mcp.exe is missing from the app folder. Download the full release zip again.",
                              "الملف Kolinsky.Mcp.exe مو موجود في مجلد التطبيق. نزّل ملف الإصدار كامل مرة ثانية."),
        ["Mcp_Generating"] = ("Making an image for {0}... {1}s", "جاري تسوية صورة لـ {0}... {1} ث"),
        ["Mcp_Done"] = ("Image sent to {0}.", "انرسلت الصورة لـ {0}."),
        ["Upd_Downloading"] = ("Downloading the update… {0}%", "جاري تحميل التحديث… {0}%"),
        ["Upd_Restarting"] = ("Installing. Kolinsky will open again in a moment.", "جاري التثبيت. البرنامج بيفتح من جديد بعد شوي."),
        ["Upd_Error"] = ("The update failed: {0}", "التحديث ما نجح: {0}"),
        ["Upd_Manual"] = ("Kolinsky can't update itself here, so the download page is open.", "البرنامج ما يقدر يحدّث نفسه هنا، ففتحت لك صفحة التحميل."),
        ["Upd_WaitImage"] = ("Wait for the current image to finish, then update.", "انتظر لين تخلص الصورة الحالية، بعدين حدّث."),
        ["HistoryEmpty"] =("Images you make will appear here.", "الصور اللي تسويها بتظهر هنا."),
        ["ShortcutHint"] =("Ctrl + Enter to generate", "Ctrl + Enter للتوليد"),
        ["Prompt"] = ("What should the image show?", "وش تبي تكون الصورة؟"),
        ["PromptHint"] = ("Write in English or Arabic.", "اكتب بالعربي أو بالإنجليزي."),
        ["Tr_Title"] = ("Language of the description", "لغة الوصف"),
        ["Tr_Enable"] = ("Translate Arabic descriptions to English", "ترجم الوصف العربي للإنجليزي"),
        ["Tr_About"] = ("The image page understands English best. The translation is made on your computer, with Mozilla's open translator.",
                        "صفحة الصور تفهم الإنجليزي أكثر. الترجمة تصير داخل جهازك، بمترجم موزيلا المفتوح."),
        ["Tr_Sent"] = ("Sent in English:", "انرسل بالإنجليزي:"),
        ["Tr_Edit"] = ("Edit the English text", "عدّل النص الإنجليزي"),
        ["Tr_EditHint"] = ("Puts the English text in the box, so you can fix a word and generate again.",
                           "يحط النص الإنجليزي في المربع، عشان تعدّل كلمة وتولّد من جديد."),
        ["Status_Translating"] = ("Translating the description…", "جاري ترجمة الوصف…"),
        ["Status_TranslateFailed"] = ("Couldn't translate the description. Try again, write it in English, or turn translation off in the settings.",
                                      "ما قدرت أترجم الوصف. جرّب مرة ثانية، أو اكتبه بالإنجليزي، أو طفّ الترجمة من الإعدادات."),
        ["Status_TranslationTooLong"] = ("The description is too long once it's in English. Make it shorter.",
                                         "الوصف يصير طويل مرة بعد الترجمة. اختصره شوي."),
        ["Improve"] = ("Improve description", "حسّن الوصف"),
        ["ImproveHint"] = ("Copies your idea with a ready request and opens the AI chat. Paste it there, then bring the answer back.",
                           "ينسخ فكرتك مع طلب جاهز ويفتح شات AI. الصقه هناك، وارجع بالرد."),
        ["Improve_Steps"] = ("Your request is copied. Paste it in the chat with Ctrl + V and send it. Then copy the answer, press Back to images and paste it over your idea.",
                             "انتسخ طلبك. الصقه في الشات بـ Ctrl + V وأرسله. بعدين انسخ الرد، واضغط رجوع للصور، والصقه مكان فكرتك."),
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
        ["ClearConfirmKeep"] = ("Delete {0} images from the history? Your favorites ({1}) stay.",
                                "تبي تحذف {0} من صور السجل؟ المفضلة ({1}) بتبقى."),
        ["Status_OnlyFavorites"] = ("Only favorites are left, and Clear all keeps them.",
                                    "ما بقى إلا المفضلة، ومسح الكل ما يحذفها."),
        ["FavoriteAdd"] = ("Add to favorites", "أضف للمفضلة"),
        ["FavoriteRemove"] = ("Remove from favorites", "شيل من المفضلة"),
        ["FavoriteHint"] = ("Favorites are kept when the history is full or cleared.",
                            "المفضلة تبقى حتى لو امتلى السجل أو مسحته."),
        ["Status_FavoriteAdded"] = ("Added to favorites.", "انضافت للمفضلة."),
        ["Status_FavoriteRemoved"] = ("Removed from favorites. It can now be deleted when the history is full.",
                                      "انشالت من المفضلة، وممكن تنحذف إذا امتلى السجل."),
        ["Status_FavoriteFailed"] = ("Couldn't save the change: {0}", "ما قدرت أحفظ التغيير: {0}"),
        ["DeleteFavoriteConfirm"] = ("This image is in your favorites. Delete it anyway?",
                                     "هذي الصورة في المفضلة. تبي تحذفها برضو؟"),
        ["SaveSticker"] = ("WhatsApp sticker…", "ملصق واتساب…"),
        ["SaveStickerHint"] = ("Saves a transparent image at WhatsApp's sticker size (512x512 WebP)",
                               "يحفظ الصورة الشفافة بمقاس ملصقات واتساب (512x512 WebP)"),
        ["Status_StickerMaking"] = ("Making the sticker…", "جاري تجهيز الملصق…"),
        ["Status_StickerSaved"] = ("Sticker saved.", "انحفظ الملصق."),
        ["Status_StickerOpaque"] = ("This image has a background. Turn on \"Transparent background\", make it again, then save the sticker.",
                                    "هالصورة لها خلفية. فعّل \"خلفية شفافة\" وولّدها من جديد، بعدين احفظ الملصق."),
        ["Status_StickerTooBig"] = ("This image has too much detail for a sticker of 100 KB. Try another one.",
                                    "تفاصيل هالصورة كثيرة على ملصق بحجم 100 كيلوبايت. جرّب صورة ثانية."),
        ["Status_StickerFailed"] = ("Couldn't make the sticker. Try again.", "ما قدرت أسوي الملصق. جرّب مرة ثانية."),
        ["ShowBrowser"] = ("Show browser", "إظهار المتصفح"),
        ["HideBrowser"] = ("Hide browser", "إخفاء المتصفح"),
        ["ShowChat"] = ("AI chat", "شات AI"),
        ["ShowImages"] = ("Back to images", "رجوع للصور"),
        ["Chat_Title"] = ("AI chat", "شات AI"),
        ["Chat_About"] = ("This is Perchance's own chat page. It's free because of the ads on it, it's for adults (18+), and AI answers can be wrong.",
                          "هذي صفحة الشات من موقع Perchance نفسه. مجانية بسبب الإعلانات اللي فيها، وهي للكبار (+18)، وردود الـ AI ممكن تكون غلط."),
        ["Chat_Reload"] = ("Reload", "إعادة تحميل"),
        ["Chat_OpenOutside"] = ("Open in my browser", "افتحه في متصفحي"),
        ["Chat_LoadFailed"] = ("The chat page did not load. Check your internet connection, then press Reload.",
                               "صفحة الشات ما فتحت. تأكد من اتصالك بالإنترنت، ثم اضغط إعادة تحميل."),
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
        ["BatchCount"] = ("How many images to make", "كم صورة تبي"),
        ["Batch_Progress"] = ("Image {0} of {1}: {2}", "الصورة {0} من {1}: {2}"),
        ["Batch_Next"] = ("Image {0} of {1} starts in {2}s…", "الصورة {0} من {1} تبدأ بعد {2} ث…"),
        ["Batch_Done"] = ("Done. {0} images saved to history.", "تم. انحفظت {0} صور في السجل."),
        ["Batch_HourCap"] = ("Stopped after image {0}: the hourly limit is reached.", "وقفت بعد الصورة رقم {0}: وصلت حد الساعة."),
        ["SearchHistory"] = ("Search history", "ابحث في السجل"),
        ["HistoryNoMatch"] = ("No images match your search.", "ما فيه صور تطابق بحثك."),
        ["OpenImage"] = ("Open", "فتح"),
        ["CopyPrompt"] = ("Copy description", "نسخ الوصف"),
        ["MakeAnother"] = ("Make another like this", "سوّ وحدة ثانية مثلها"),
        ["DragHint"] = ("Drag the image into another app or folder", "اسحب الصورة لأي برنامج أو مجلد"),
        ["Status_ClipboardBusy"] = ("Another program is using the clipboard. Try again.", "برنامج ثاني ماسك الحافظة. جرّب مرة ثانية."),
        ["Status_SaveFailed"] = ("Couldn't save the image: {0}", "ما قدرت أحفظ الصورة: {0}"),
        ["Status_OpenFailed"] = ("Couldn't open it: {0}", "ما قدرت أفتحه: {0}"),
        ["Status_HistoryUnreadable"] = ("Couldn't read the saved history, so it's hidden for now. New images are still saved.",
                                        "ما قدرت أقرأ السجل المحفوظ، فهو مخفي الحين. الصور الجديدة تنحفظ عادي."),
        ["Disclaimer"] = ("Unofficial app. Images are made by a free community page on perchance.org, which can change or stop at any time.", "برنامج غير رسمي. الصور تتسوّى عن طريق صفحة مجانية على perchance.org، وممكن تتغير أو توقف في أي وقت."),
    };
}
