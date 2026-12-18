import { useState } from 'react';
import { AlertTriangle, Check, Copy, Download, Globe, ShieldCheck, Terminal } from 'lucide-react';

type Lang = 'ar' | 'en';

const COPY = {
  ar: {
    dir: 'rtl' as const,
    statusBadge: 'SMARTCLASS_Setup.exe لم يُنشأ بعد (بيئة لينكس لا تبني ملفات EXE)',
    title: 'SMARTCLASS — تجهيز مثبّت ويندوز SMARTCLASS_Setup.exe',
    warning:
      'لم يتم إنشاء ملف SMARTCLASS_Setup.exe داخل هذه البيئة لأنها خادم لينكس يفتقر إلى .NET 8 SDK و Inno Setup 6 (ISCC.exe). تم تجهيز كامل ملفات المثبّت وسكريبت البناء التلقائي وملف GitHub Actions لتوليد SMARTCLASS_Setup.exe الفعلي على بيئة ويندوز 64-بت.',
    optionATitle: 'الخيار الأول (موصى به — دون تثبيت أي أدوات على جهازك): GitHub Actions',
    optionADesc:
      'ارفع المشروع إلى GitHub وشغّل سير العمل (.github/workflows/build-windows-installer.yml). سيقوم خادم ويندوز الحقيقي (windows-latest) بتشغيل الاختبارات وبناء وتجربة SMARTCLASS_Setup.exe وتوفيره للتنزيل المباشر من Artifacts.',
    optionBTitle: 'الخيار الثاني: بناء SMARTCLASS_Setup.exe بأمر واحد على أي جهاز ويندوز',
    downloadSourceBtn: 'تنزيل حزمة البناء (تحتوي السكريبتات والكود المصدري)',
    switchLang: 'English',
    metaSummary: '59 ملفاً • 81.6 كيلوبايت • يتضمن SmartClassSetup.iss و Arabic.isl و build-installer.ps1 و GitHub Workflow',
    checksumLabel: 'SHA-256',
    copyBtn: 'نسخ أوامر البناء',
    copiedBtn: 'تم النسخ',
  },
  en: {
    dir: 'ltr' as const,
    statusBadge: 'SMARTCLASS_Setup.exe NOT YET GENERATED (Linux container lacks Windows toolchain)',
    title: 'SMARTCLASS — Windows Installer Pipeline (SMARTCLASS_Setup.exe)',
    warning:
      'SMARTCLASS_Setup.exe has NOT been generated inside this environment because this is a sandboxed Linux container without .NET 8 SDK or Inno Setup 6 (ISCC.exe). Complete self-contained x64 publish profiles, Inno Setup 6 Arabic/English scripts, a one-command PowerShell builder, and a windows-latest GitHub Actions workflow are ready to produce the real verified SMARTCLASS_Setup.exe.',
    optionATitle: 'Option A (Recommended — Zero Local Tools Needed): GitHub Actions (windows-latest)',
    optionADesc:
      'Push this repository to GitHub and run ".github/workflows/build-windows-installer.yml". Microsoft\'s real Windows Server 64-bit runner executes dotnet test, builds the self-contained win-x64 app, compiles SMARTCLASS_Setup.exe via Inno Setup 6, smoke-tests silent install/shortcuts, and publishes SMARTCLASS_Setup.exe as a direct downloadable artifact.',
    optionBTitle: 'Option B: Build SMARTCLASS_Setup.exe Locally on Windows 10/11 (One Command)',
    downloadSourceBtn: 'Download Build Source & Installer Scripts',
    switchLang: 'العربية',
    metaSummary: '59 files • 81.6 KB • Includes SmartClassSetup.iss, Arabic.isl, build-installer.ps1, and GitHub Workflow',
    checksumLabel: 'SHA-256',
    copyBtn: 'Copy Commands',
    copiedBtn: 'Copied',
  },
};

const BUILD_COMMANDS = `# Install build tools once on Windows build machine (end users NEVER need these):
winget install Microsoft.DotNet.SDK.8
winget install JRSoftware.InnoSetup

# Build, run all xUnit tests, publish self-contained x64, and compile SMARTCLASS_Setup.exe:
cd smartclass-windows
Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass
.\\installer\\build-installer.ps1

# Output installer:
# smartclass-windows\\dist\\SMARTCLASS_Setup.exe`;

export default function App() {
  const [lang, setLang] = useState<Lang>('ar');
  const [copied, setCopied] = useState(false);
  const t = COPY[lang];

  const handleCopy = async () => {
    try {
      await navigator.clipboard.writeText(BUILD_COMMANDS);
      setCopied(true);
      setTimeout(() => setCopied(false), 2000);
    } catch {
      // Clipboard unavailable
    }
  };

  return (
    <div
      dir={t.dir}
      className="min-h-screen bg-[#0B192C] text-slate-100 flex items-center justify-center p-6 font-sans"
    >
      <div className="w-full max-w-3xl bg-[#10243E] border border-[#244672] rounded-2xl shadow-2xl p-6 sm:p-8 space-y-6">
        <div className="flex flex-wrap items-center justify-between gap-3 border-b border-[#244672] pb-5">
          <div>
            <div className="inline-flex items-center gap-2 text-xs font-semibold text-amber-300 bg-amber-500/15 border border-amber-400/30 px-3 py-1 rounded-md mb-2">
              <AlertTriangle className="w-4 h-4 shrink-0" />
              <span>{t.statusBadge}</span>
            </div>
            <h1 className="text-2xl font-bold text-white tracking-tight">{t.title}</h1>
          </div>

          <button
            type="button"
            onClick={() => setLang(lang === 'ar' ? 'en' : 'ar')}
            className="inline-flex items-center gap-2 px-3.5 py-2 rounded-lg bg-[#162E4D] hover:bg-[#1E3E66] border border-[#244672] text-sm font-semibold text-slate-100 transition-colors cursor-pointer"
          >
            <Globe className="w-4 h-4 text-sky-400" />
            <span>{t.switchLang}</span>
          </button>
        </div>

        <div className="bg-[#0B192C] border border-amber-400/30 rounded-xl p-4 text-sm text-slate-200 leading-relaxed">
          {t.warning}
        </div>

        <div className="bg-[#162E4D] border border-[#244672] rounded-xl p-5 space-y-2">
          <h2 className="text-sm font-bold text-sky-300">{t.optionATitle}</h2>
          <p className="text-sm text-slate-200 leading-relaxed">{t.optionADesc}</p>
        </div>

        <div className="bg-[#162E4D] border border-[#244672] rounded-xl p-5 space-y-4">
          <div className="flex items-center justify-between gap-3 flex-wrap">
            <h2 className="text-sm font-bold text-sky-300 inline-flex items-center gap-2">
              <Terminal className="w-4 h-4" />
              <span>{t.optionBTitle}</span>
            </h2>
            <button
              type="button"
              onClick={handleCopy}
              className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg bg-[#0B192C] hover:bg-[#1E3E66] border border-[#244672] text-xs font-semibold text-slate-200 transition-colors cursor-pointer"
            >
              {copied ? <Check className="w-3.5 h-3.5 text-emerald-400" /> : <Copy className="w-3.5 h-3.5 text-sky-400" />}
              <span>{copied ? t.copiedBtn : t.copyBtn}</span>
            </button>
          </div>
          <pre
            dir="ltr"
            className="bg-[#06111F] border border-[#244672] rounded-xl p-4 text-xs text-sky-200 font-mono overflow-x-auto leading-relaxed"
          >
            {BUILD_COMMANDS}
          </pre>

          <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3 pt-2 border-t border-[#244672]">
            <div className="text-xs text-slate-300 space-y-1">
              <div>{t.metaSummary}</div>
              <div className="inline-flex items-center gap-1.5 text-slate-400">
                <ShieldCheck className="w-3.5 h-3.5 text-emerald-400 shrink-0" />
                <span>{t.checksumLabel}:</span>
                <code dir="ltr" className="text-sky-300 font-mono break-all">
                  a0621adb329dec38427d4797f0097d16238eb70a518555a9d7ce0b0ec362326d
                </code>
              </div>
            </div>
            <a
              href="/smartclass-windows-phase2.zip"
              download="smartclass-windows-phase2.zip"
              className="inline-flex items-center justify-center gap-2 px-4 py-2.5 rounded-lg bg-sky-400 hover:bg-sky-300 text-[#061322] font-bold text-xs transition-colors shrink-0"
            >
              <Download className="w-4 h-4" />
              <span>{t.downloadSourceBtn}</span>
            </a>
          </div>
        </div>
      </div>
    </div>
  );
}
