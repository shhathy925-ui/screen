using SmartClass.Core.Models;

namespace SmartClass.Core.Localization;

/// <summary>
/// Authoritative, 100%-offline Arabic (RTL) and English (LTR) localization catalog.
/// Every UI element, menu, tooltip, confirmation, status, and error message must resolve from this catalog.
/// </summary>
public static class LocalizationCatalog
{
    private static readonly IReadOnlyDictionary<string, string> ArabicStrings = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        // Brand & Window
        ["App.Name"] = "SMARTCLASS",
        ["App.Subtitle"] = "نظام تعليمي تفاعلي محلي دون إنترنت",
        ["App.WindowTitle"] = "SMARTCLASS — السبورة الذكية التفاعلية",
        ["App.OfflineBadge"] = "وضع محلي دون إنترنت",

        // Navigation
        ["Nav.Whiteboard"] = "السبورة والملفات",
        ["Nav.Library"] = "مكتبة الدروس",
        ["Nav.Pairing"] = "الربط والشاشة",
        ["Nav.Settings"] = "الإعدادات",
        ["Nav.FullscreenEnter"] = "ملء الشاشة",
        ["Nav.FullscreenExit"] = "إنهاء ملء الشاشة",
        ["Nav.SwitchLanguage"] = "English",
        ["Nav.ToggleTheme"] = "تبديل المظهر",

        // Whiteboard & PDF Tools
        ["Whiteboard.UntitledLesson"] = "درس جديد بدون عنوان",
        ["Whiteboard.LessonTitlePlaceholder"] = "عنوان الدرس...",
        ["Whiteboard.SubjectPlaceholder"] = "المادة الدراسية...",
        ["Whiteboard.Tool.Pen"] = "قلم",
        ["Whiteboard.Tool.Highlighter"] = "قلم تمييز",
        ["Whiteboard.Tool.Eraser"] = "ممحاة",
        ["Whiteboard.Tool.Line"] = "خط مستقيم",
        ["Whiteboard.Tool.Rectangle"] = "مستطيل",
        ["Whiteboard.Tool.Ellipse"] = "دائرة / شكل بيضاوي",
        ["Whiteboard.Tool.Arrow"] = "سهم",
        ["Whiteboard.Thickness"] = "السُمك",
        ["Whiteboard.Colors"] = "الألوان",
        ["Whiteboard.Undo"] = "تراجع",
        ["Whiteboard.Redo"] = "إعادة",
        ["Whiteboard.ClearPage"] = "مسح التعليقات",
        ["Whiteboard.NewLesson"] = "درس جديد",
        ["Whiteboard.OpenPdf"] = "فتح ملف PDF",
        ["Whiteboard.InsertImage"] = "إدراج صورة",
        ["Whiteboard.SaveLesson"] = "حفظ الدرس",
        ["Whiteboard.ExportPdf"] = "تصدير PDF",
        ["Whiteboard.AddPage"] = "إضافة صفحة",
        ["Whiteboard.DeletePage"] = "حذف الصفحة",
        ["Whiteboard.PreviousPage"] = "الصفحة السابقة",
        ["Whiteboard.NextPage"] = "الصفحة التالية",
        ["Whiteboard.PageIndicator"] = "الصفحة {0} من {1}",
        ["Whiteboard.SavedSuccess"] = "تم حفظ الدرس بنجاح في التخزين المحلي.",
        ["Whiteboard.ExportedSuccess"] = "تم تصدير الدرس المعلّق بصيغة PDF بنجاح.",
        ["Whiteboard.PdfImportedSuccess"] = "تم استيراد {0} صفحة من ملف PDF بنجاح.",
        ["Whiteboard.ImageInsertedSuccess"] = "تم إدراج الصورة على الصفحة الحالية.",
        ["Whiteboard.ConfirmClearTitle"] = "تأكيد مسح التعليقات",
        ["Whiteboard.ConfirmClearMessage"] = "هل تريد مسح جميع الرسومات والأشكال في الصفحة الحالية؟ يمكنك التراجع عن ذلك لاحقاً.",
        ["Whiteboard.ConfirmDeletePageTitle"] = "تأكيد حذف الصفحة",
        ["Whiteboard.ConfirmDeletePageMessage"] = "هل تريد حذف الصفحة الحالية من الدرس؟",

        // Library & Sessions
        ["Library.Title"] = "مكتبة الدروس المحلية",
        ["Library.Subtitle"] = "جميع الدروس محفوظة محلياً في قاعدة بيانات SQLite دون إنترنت",
        ["Library.SearchPlaceholder"] = "ابحث عن درس بالعنوان أو المادة...",
        ["Library.Refresh"] = "تحديث",
        ["Library.Open"] = "فتح في السبورة",
        ["Library.Delete"] = "حذف",
        ["Library.Empty"] = "لا توجد دروس محفوظة بعد. أنشئ درساً من السبورة واضغط على حفظ الدرس.",
        ["Library.PagesCount"] = "{0} صفحة",
        ["Library.LastUpdated"] = "آخر تحديث: {0}",
        ["Library.ConfirmDeleteTitle"] = "حذف الدرس",
        ["Library.ConfirmDeleteMessage"] = "هل أنت متأكد من حذف الدرس «{0}» نهائياً؟",
        ["Library.SessionsTitle"] = "سجل جلسات الاتصال المحلية",
        ["Library.SessionsEmpty"] = "لم يتم تسجيل أي جلسات اتصال محلية بعد.",
        ["Library.SessionConnected"] = "الجهاز: {0} ({1})",

        // Pairing & Local Connection
        ["Pairing.Title"] = "الربط المحلي عبر رمز QR",
        ["Pairing.Subtitle"] = "اتصال مباشر عبر شبكة Wi-Fi المحلية أو نقطة الاتصال دون الحاجة إلى إنترنت",
        ["Pairing.StartServer"] = "تشغيل الخادم المحلي",
        ["Pairing.StopServer"] = "إيقاف الخادم المحلي",
        ["Pairing.RegeneratePin"] = "تحديث رمز الجلسة و QR",
        ["Pairing.DisconnectClient"] = "قطع اتصال الجهاز اللوحي",
        ["Pairing.BoardIpLabel"] = "عنوان الشبكة المحلي (IP):",
        ["Pairing.WsPortLabel"] = "منفذ الإشارة (WebSocket):",
        ["Pairing.HttpPortLabel"] = "منفذ نقل الملفات (HTTP):",
        ["Pairing.SessionPinLabel"] = "رمز الجلسة المؤقت (PIN):",
        ["Pairing.StatusLabel"] = "حالة الاتصال:",
        ["Pairing.QrHint"] = "امسح هذا الرمز من تطبيق SMARTCLASS على جهاز سامسونج اللوحي للربط الفوري دون إنترنت.",
        ["Pairing.ServerStoppedHint"] = "الخادم المحلي متوقف. اضغط على «تشغيل الخادم المحلي» لتوليد رمز QR واستقبال اتصال الجهاز اللوحي.",
        ["Pairing.ConnectedDeviceTitle"] = "الجهاز اللوحي المتصل",
        ["Pairing.NoConnectedDevice"] = "لا يوجد جهاز لوحي متصل حالياً.",
        ["Pairing.LatencyLabel"] = "زمن الاستجابة: {0} مللي ثانية",
        ["Pairing.ScreenShareSectionTitle"] = "استقبال بث شاشة أندرويد (WebRTC)",
        ["Pairing.ScreenShareNotImplemented"] = "غير مُنفّذ بعد — مجدول للمرحلة الخامسة (Phase 5): سيتم في المرحلة الخامسة ربط مستقبل فيديو WebRTC H.264 الحقيقي لعرض شاشة جهاز سامسونج اللوحي مباشرة بملء الشاشة.",

        // Connection States
        ["Connection.Stopped"] = "متوقف",
        ["Connection.WaitingForDevice"] = "بانتظار اتصال الجهاز اللوحي",
        ["Connection.Authenticating"] = "جارٍ التحقق من رمز الجلسة...",
        ["Connection.Connected"] = "متصل محلياً",
        ["Connection.Reconnecting"] = "جارٍ إعادة الاتصال...",
        ["Connection.Error"] = "خطأ في الشبكة المحلية",

        // Settings
        ["Settings.Title"] = "إعدادات النظام",
        ["Settings.Subtitle"] = "تُحفظ الإعدادات محلياً وتُستعاد تلقائياً عند إعادة تشغيل التطبيق",
        ["Settings.LanguageLabel"] = "لغة الواجهة",
        ["Settings.LanguageArabic"] = "العربية (من اليمين إلى اليسار)",
        ["Settings.LanguageEnglish"] = "English (من اليسار إلى اليمين)",
        ["Settings.ThemeLabel"] = "مظهر التطبيق",
        ["Settings.ThemeDark"] = "المظهر الداكن (أزرق كحلي)",
        ["Settings.ThemeLight"] = "المظهر الفاتح (أبيض)",
        ["Settings.BoardNameLabel"] = "اسم السبورة الذكية على الشبكة المحلية",
        ["Settings.SignalingPortLabel"] = "منفذ WebSocket المحلي",
        ["Settings.HttpPortLabel"] = "منفذ HTTP لنقل الملفات",
        ["Settings.DiscoveryPortLabel"] = "منفذ الاكتشاف المحلي (UDP)",
        ["Settings.AutoStartServerLabel"] = "تشغيل الخادم المحلي تلقائياً عند فتح التطبيق",
        ["Settings.SaveButton"] = "حفظ الإعدادات",
        ["Settings.SavedSuccess"] = "تم حفظ الإعدادات محلياً بنجاح.",
        ["Settings.InvalidPortError"] = "يجب أن تكون أرقام المنافذ بين 1024 و 65535 وأن تكون مختلفة عن بعضها.",

        // Errors & Dialogs
        ["Dialog.Ok"] = "موافق",
        ["Dialog.Cancel"] = "إلغاء",
        ["Dialog.ErrorTitle"] = "حدث خطأ",
        ["Dialog.InfoTitle"] = "معلومة",
        ["Dialog.PdfFilter"] = "ملفات PDF (*.pdf)|*.pdf",
        ["Dialog.ImageFilter"] = "ملفات الصور (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp",
        ["Error.NoLocalNetworkAdapter"] = "لم يتم العثور على شبكة Wi-Fi محلية أو نقطة اتصال نشطة. يرجى تفعيل الشبكة المحلية والمحاولة مجدداً.",
        ["Error.PortAlreadyInUse"] = "أحد المنافذ المحلية مستخدم بالفعل بواسطة تطبيق آخر. غيّر المنفذ من الإعدادات.",
        ["Error.FirewallOrPermissionDenied"] = "تعذر تشغيل الخادم المحلي بسبب جدار الحماية أو صلاحيات النظام. يرجى السماح للتطبيق عبر جدار حماية ويندوز أو تشغيل سكريبت التهيئة.",
        ["Error.InvalidSessionPin"] = "تم رفض محاولة اتصال برمز جلسة (PIN) غير صحيح.",
        ["Error.SessionLockedOut"] = "تم قفل الجلسة مؤقتاً بسبب تكرار إدخال رمز خاطئ. يرجى تحديث رمز الجلسة.",
        ["Error.ClientHeartbeatTimeout"] = "انقطع الاتصال مع الجهاز اللوحي (انتهت مهلة الاستجابة).",
        ["Error.ProtocolMismatch"] = "عدم توافق في إصدار البروتوكول بين الجهاز اللوحي والسبورة.",
        ["Error.UnexpectedServerFailure"] = "حدث خطأ غير متوقع في الخادم المحلي: {0}",
        ["Error.PdfOpenFailed"] = "تعذر فتح ملف PDF المحدد. تأكد من سلامة الملف وأنه غير محمي بكلمة مرور.",
        ["Error.PdfExportFailed"] = "تعذر تصدير ملف PDF. تحقق من صلاحيات الحفظ في المجلد المحدد.",
        ["Error.ImageInsertFailed"] = "تعذر إدراج الصورة المحددة.",
        ["Error.LessonSaveFailed"] = "تعذر حفظ الدرس في قاعدة البيانات المحلية.",
        ["Error.LessonLoadFailed"] = "تعذر تحميل الدرس من قاعدة البيانات المحلية.",
        ["Session.Reason.DisconnectedByTeacher"] = "تم قطع الاتصال من السبورة",
        ["Session.Reason.ClientDisconnected"] = "انقطع اتصال الجهاز اللوحي",
        ["Session.Reason.HeartbeatTimeout"] = "انتهت مهلة الاتصال",
        ["Session.Reason.ServerStopped"] = "تم إيقاف الخادم المحلي",
        ["Session.Reason.ReplacedByNewConnection"] = "تم استبدال الجلسة باتصال جديد",
        ["Session.Reason.Active"] = "جلسة نشطة"
    };

    private static readonly IReadOnlyDictionary<string, string> EnglishStrings = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        // Brand & Window
        ["App.Name"] = "SMARTCLASS",
        ["App.Subtitle"] = "Offline Interactive Classroom System",
        ["App.WindowTitle"] = "SMARTCLASS — Interactive Smartboard",
        ["App.OfflineBadge"] = "100% Offline Local Mode",

        // Navigation
        ["Nav.Whiteboard"] = "Whiteboard & PDF",
        ["Nav.Library"] = "Lesson Library",
        ["Nav.Pairing"] = "Pairing & Screen",
        ["Nav.Settings"] = "Settings",
        ["Nav.FullscreenEnter"] = "Full Screen",
        ["Nav.FullscreenExit"] = "Exit Full Screen",
        ["Nav.SwitchLanguage"] = "العربية",
        ["Nav.ToggleTheme"] = "Toggle Theme",

        // Whiteboard & PDF Tools
        ["Whiteboard.UntitledLesson"] = "Untitled Lesson",
        ["Whiteboard.LessonTitlePlaceholder"] = "Lesson title...",
        ["Whiteboard.SubjectPlaceholder"] = "Subject...",
        ["Whiteboard.Tool.Pen"] = "Pen",
        ["Whiteboard.Tool.Highlighter"] = "Highlighter",
        ["Whiteboard.Tool.Eraser"] = "Eraser",
        ["Whiteboard.Tool.Line"] = "Line",
        ["Whiteboard.Tool.Rectangle"] = "Rectangle",
        ["Whiteboard.Tool.Ellipse"] = "Ellipse / Circle",
        ["Whiteboard.Tool.Arrow"] = "Arrow",
        ["Whiteboard.Thickness"] = "Size",
        ["Whiteboard.Colors"] = "Colors",
        ["Whiteboard.Undo"] = "Undo",
        ["Whiteboard.Redo"] = "Redo",
        ["Whiteboard.ClearPage"] = "Clear Ink",
        ["Whiteboard.NewLesson"] = "New Lesson",
        ["Whiteboard.OpenPdf"] = "Open PDF",
        ["Whiteboard.InsertImage"] = "Insert Image",
        ["Whiteboard.SaveLesson"] = "Save Lesson",
        ["Whiteboard.ExportPdf"] = "Export PDF",
        ["Whiteboard.AddPage"] = "Add Page",
        ["Whiteboard.DeletePage"] = "Delete Page",
        ["Whiteboard.PreviousPage"] = "Previous Page",
        ["Whiteboard.NextPage"] = "Next Page",
        ["Whiteboard.PageIndicator"] = "Page {0} of {1}",
        ["Whiteboard.SavedSuccess"] = "Lesson saved successfully to local storage.",
        ["Whiteboard.ExportedSuccess"] = "Annotated lesson exported to PDF successfully.",
        ["Whiteboard.PdfImportedSuccess"] = "Imported {0} PDF page(s) successfully.",
        ["Whiteboard.ImageInsertedSuccess"] = "Image inserted onto the current page.",
        ["Whiteboard.ConfirmClearTitle"] = "Clear Page Annotations",
        ["Whiteboard.ConfirmClearMessage"] = "Clear all drawings and shapes on the current page? You can undo this action.",
        ["Whiteboard.ConfirmDeletePageTitle"] = "Delete Page",
        ["Whiteboard.ConfirmDeletePageMessage"] = "Are you sure you want to delete the current page from this lesson?",

        // Library & Sessions
        ["Library.Title"] = "Local Lesson Library",
        ["Library.Subtitle"] = "All lessons are stored locally in SQLite without internet access",
        ["Library.SearchPlaceholder"] = "Search lessons by title or subject...",
        ["Library.Refresh"] = "Refresh",
        ["Library.Open"] = "Open in Whiteboard",
        ["Library.Delete"] = "Delete",
        ["Library.Empty"] = "No saved lessons yet. Create a lesson in the Whiteboard and click Save Lesson.",
        ["Library.PagesCount"] = "{0} page(s)",
        ["Library.LastUpdated"] = "Updated: {0}",
        ["Library.ConfirmDeleteTitle"] = "Delete Lesson",
        ["Library.ConfirmDeleteMessage"] = "Permanently delete lesson \"{0}\"?",
        ["Library.SessionsTitle"] = "Local Connection Session History",
        ["Library.SessionsEmpty"] = "No local connection sessions have been recorded yet.",
        ["Library.SessionConnected"] = "Device: {0} ({1})",

        // Pairing & Local Connection
        ["Pairing.Title"] = "Offline QR Code Pairing",
        ["Pairing.Subtitle"] = "Direct connection over local Wi-Fi or hotspot with zero internet dependency",
        ["Pairing.StartServer"] = "Start Local Server",
        ["Pairing.StopServer"] = "Stop Local Server",
        ["Pairing.RegeneratePin"] = "Refresh PIN & QR Code",
        ["Pairing.DisconnectClient"] = "Disconnect Tablet",
        ["Pairing.BoardIpLabel"] = "Local Network IP:",
        ["Pairing.WsPortLabel"] = "Signaling Port (WebSocket):",
        ["Pairing.HttpPortLabel"] = "File Transfer Port (HTTP):",
        ["Pairing.SessionPinLabel"] = "One-Time Session PIN:",
        ["Pairing.StatusLabel"] = "Connection Status:",
        ["Pairing.QrHint"] = "Scan this QR code from the SMARTCLASS Android tablet app to pair immediately offline.",
        ["Pairing.ServerStoppedHint"] = "Local server is stopped. Click \"Start Local Server\" to generate a QR code and accept tablet connections.",
        ["Pairing.ConnectedDeviceTitle"] = "Connected Tablet",
        ["Pairing.NoConnectedDevice"] = "No tablet is currently connected.",
        ["Pairing.LatencyLabel"] = "Latency: {0} ms",
        ["Pairing.ScreenShareSectionTitle"] = "Android Screen Sharing Receiver (WebRTC)",
        ["Pairing.ScreenShareNotImplemented"] = "NOT IMPLEMENTED YET — Scheduled for Phase 5: Real-time WebRTC H.264 video reception and full-screen presentation will be wired in Phase 5.",

        // Connection States
        ["Connection.Stopped"] = "Stopped",
        ["Connection.WaitingForDevice"] = "Waiting for Tablet",
        ["Connection.Authenticating"] = "Authenticating PIN...",
        ["Connection.Connected"] = "Connected Locally",
        ["Connection.Reconnecting"] = "Reconnecting...",
        ["Connection.Error"] = "Local Network Error",

        // Settings
        ["Settings.Title"] = "System Settings",
        ["Settings.Subtitle"] = "Settings are persisted locally and restored automatically after restart",
        ["Settings.LanguageLabel"] = "Interface Language",
        ["Settings.LanguageArabic"] = "العربية (Right-to-Left)",
        ["Settings.LanguageEnglish"] = "English (Left-to-Right)",
        ["Settings.ThemeLabel"] = "Application Theme",
        ["Settings.ThemeDark"] = "Dark Theme (Deep Navy)",
        ["Settings.ThemeLight"] = "Light Theme (Crisp White)",
        ["Settings.BoardNameLabel"] = "Smartboard Name on Local Network",
        ["Settings.SignalingPortLabel"] = "Local WebSocket Port",
        ["Settings.HttpPortLabel"] = "Local HTTP File Port",
        ["Settings.DiscoveryPortLabel"] = "Local UDP Discovery Port",
        ["Settings.AutoStartServerLabel"] = "Automatically start local server on launch",
        ["Settings.SaveButton"] = "Save Settings",
        ["Settings.SavedSuccess"] = "Settings saved locally.",
        ["Settings.InvalidPortError"] = "Port numbers must be unique values between 1024 and 65535.",

        // Errors & Dialogs
        ["Dialog.Ok"] = "OK",
        ["Dialog.Cancel"] = "Cancel",
        ["Dialog.ErrorTitle"] = "Error",
        ["Dialog.InfoTitle"] = "Information",
        ["Dialog.PdfFilter"] = "PDF Documents (*.pdf)|*.pdf",
        ["Dialog.ImageFilter"] = "Image Files (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp",
        ["Error.NoLocalNetworkAdapter"] = "No active local Wi-Fi or hotspot adapter was found. Enable your local network and retry.",
        ["Error.PortAlreadyInUse"] = "One of the configured local ports is already in use by another application. Change ports in Settings.",
        ["Error.FirewallOrPermissionDenied"] = "Could not start the local server due to Windows Firewall or HTTP URLACL permissions. Allow SMARTCLASS through Windows Firewall or run the setup script.",
        ["Error.InvalidSessionPin"] = "A pairing attempt was rejected due to an invalid session PIN.",
        ["Error.SessionLockedOut"] = "Session temporarily locked after repeated invalid PIN attempts. Please refresh the session PIN.",
        ["Error.ClientHeartbeatTimeout"] = "Connection to the tablet timed out.",
        ["Error.ProtocolMismatch"] = "Protocol version mismatch between tablet and smartboard.",
        ["Error.UnexpectedServerFailure"] = "Unexpected local server failure: {0}",
        ["Error.PdfOpenFailed"] = "Failed to open the selected PDF file. Ensure it is valid and not password-protected.",
        ["Error.PdfExportFailed"] = "Failed to export the annotated PDF file. Check write permissions for the destination folder.",
        ["Error.ImageInsertFailed"] = "Failed to insert the selected image.",
        ["Error.LessonSaveFailed"] = "Failed to save the lesson to the local SQLite database.",
        ["Error.LessonLoadFailed"] = "Failed to load the lesson from the local SQLite database.",
        ["Session.Reason.DisconnectedByTeacher"] = "Disconnected by smartboard",
        ["Session.Reason.ClientDisconnected"] = "Tablet disconnected",
        ["Session.Reason.HeartbeatTimeout"] = "Connection timed out",
        ["Session.Reason.ServerStopped"] = "Local server stopped",
        ["Session.Reason.ReplacedByNewConnection"] = "Replaced by new connection",
        ["Session.Reason.Active"] = "Active session"
    };

    public static IReadOnlyCollection<string> ArabicKeys => ArabicStrings.Keys.ToList();
    public static IReadOnlyCollection<string> EnglishKeys => EnglishStrings.Keys.ToList();

    public static string Get(LanguageCode language, string key)
    {
        var table = language == LanguageCode.English ? EnglishStrings : ArabicStrings;
        if (table.TryGetValue(key, out var value))
        {
            return value;
        }

        throw new KeyNotFoundException($"Missing localization key '{key}' for language '{language}'.");
    }

    public static string Format(LanguageCode language, string key, params object[] args)
    {
        var template = Get(language, key);
        return string.Format(template, args);
    }

    public static string GetErrorString(LanguageCode language, NetworkErrorCode errorCode, string? detail = null)
    {
        return errorCode switch
        {
            NetworkErrorCode.NoLocalNetworkAdapter => Get(language, "Error.NoLocalNetworkAdapter"),
            NetworkErrorCode.PortAlreadyInUse => Get(language, "Error.PortAlreadyInUse"),
            NetworkErrorCode.FirewallOrPermissionDenied => Get(language, "Error.FirewallOrPermissionDenied"),
            NetworkErrorCode.InvalidSessionPin => Get(language, "Error.InvalidSessionPin"),
            NetworkErrorCode.SessionLockedOut => Get(language, "Error.SessionLockedOut"),
            NetworkErrorCode.ClientHeartbeatTimeout => Get(language, "Error.ClientHeartbeatTimeout"),
            NetworkErrorCode.ProtocolMismatch => Get(language, "Error.ProtocolMismatch"),
            NetworkErrorCode.UnexpectedServerFailure => Format(language, "Error.UnexpectedServerFailure", detail ?? string.Empty),
            _ => string.Empty
        };
    }

    public static string GetConnectionStateString(LanguageCode language, ConnectionState state) => state switch
    {
        ConnectionState.Stopped => Get(language, "Connection.Stopped"),
        ConnectionState.WaitingForDevice => Get(language, "Connection.WaitingForDevice"),
        ConnectionState.Authenticating => Get(language, "Connection.Authenticating"),
        ConnectionState.Connected => Get(language, "Connection.Connected"),
        ConnectionState.Reconnecting => Get(language, "Connection.Reconnecting"),
        ConnectionState.Error => Get(language, "Connection.Error"),
        _ => Get(language, "Connection.Stopped")
    };

    public static string GetSessionEndReasonString(LanguageCode language, string? reasonCode) => reasonCode switch
    {
        "disconnected_by_teacher" => Get(language, "Session.Reason.DisconnectedByTeacher"),
        "client_disconnected" => Get(language, "Session.Reason.ClientDisconnected"),
        "heartbeat_timeout" => Get(language, "Session.Reason.HeartbeatTimeout"),
        "server_stopped" => Get(language, "Session.Reason.ServerStopped"),
        "replaced_by_new_connection" => Get(language, "Session.Reason.ReplacedByNewConnection"),
        null or "" => Get(language, "Session.Reason.Active"),
        _ => reasonCode
    };
}
