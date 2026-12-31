/* AegisLock Control Center Frontend (WebView2 + Browser Preview Fallback) */
(() => {
  const I18N = {
    en: {
      tagline: "SYSTEM Focus Engine",
      nav_dashboard: "Dashboard",
      nav_profiles: "Profiles",
      nav_websites: "Websites & Bundles",
      nav_apps: "Applications",
      nav_protection: "Hardening & Unlock",
      nav_schedules: "Schedules",
      nav_activity: "Audit Log",
      nav_settings: "Settings",
      refresh: "Sync",
      locked_banner: "Lock Active — Config changes, uninstall, Task Manager, Regedit, and non-whitelisted apps are blocked by SYSTEM service.",
      unlock_btn: "Unlock",
      indefinite: "Open",
      kpi_focus: "Focus Today",
      kpi_streak: "Streak",
      kpi_streak_sub: "Consecutive days",
      kpi_blocked: "Blocked Today",
      kpi_blocked_sub: "Distractions stopped",
      kpi_domains: "Allowed Domains",
      chart_title: "7-Day Focus History",
      chart_sub: "Minutes per day",
      bundles_quick: "Quick Service Bundles",
      bundles_sub: "Includes hidden CDN & API hosts",
      create_profile: "Create Focus Profile",
      profiles_hint: "Switch between strict exam presets and study presets",
      add: "Add",
      custom_domains: "Allowed Websites",
      smart_bundles: "Smart Service Bundles",
      browsers_title: "Protected Browsers (HKLM Engine-Level Policies)",
      browsers_sub: "Applies to all profiles, Incognito & Guest windows",
      allowed_apps: "Allowed Applications (Exact EXE Paths)",
      allowed_apps_sub: "Everything else in Session 1 is closed",
      browse: "Browse",
      hard_block_title: "Hard-Blocked Processes (Killed by SYSTEM)",
      hard_block_sub: "Instant Session 1 termination",
      prefix_title: "Allowed Folder Prefixes",
      hardening_title: "Anti-Bypass Hardening",
      hardening_badge: "SYSTEM Hardened",
      unlock_title: "Unlock Mechanism",
      unlock_sub: "Stored as PBKDF2-HMAC-SHA256",
      unlock_mode_label: "Active Unlock Mode",
      unlock_mode_hint: "Choose friction required to unlock before timer ends",
      limits_count_label: "Required Limits per Unlock",
      limits_count_hint: "Solve N distinct analytical limits (comma-separated) to disarm",
      limits_diff_label: "Limits Rigor Level",
      limits_diff_hint: "Hard & Brutal use 2BAC/SM compound exp, trig, ln & radical limits",
      cooldown_label: "Exponential Cooldown",
      cooldown_hint: "Wrong attempts double lockout: 30s -> 60s -> 120s -> 300s",
      set_password: "Set / Change Master Password (optional)",
      save: "Save",
      sample_limit: "Preview Math Limits Unlock Challenge",
      regenerate: "Generate Another",
      add_schedule: "Add Recurring Focus Block",
      schedule_hint: "SYSTEM service enforces schedules automatically even after reboot",
      audit_title: "Security & Enforcement Timeline",
      export_json: "Export JSON",
      health_title: "System Health & Integrity",
      updates_title: "Updates & Data",
      github_releases: "GitHub Releases (MSI Updates)",
      github_releases_sub: "In-place MSI upgrade keeps your profiles & history",
      check_updates: "Check Updates",
      backup_config: "Export / Import Config",
      backup_config_sub: "Backup profiles, bundles & schedules as JSON",
      export: "Export",
      import: "Import",
      diag_title: "Emergency Diagnostics",
      diag_sub: "Open ProgramData folder containing logs & backups",
      open_data_dir: "Open Data Folder",
      cancel: "Cancel",
      verify_unlock: "Verify & Unlock",
    },
    ar: {
      tagline: "محرك التركيز على مستوى النظام",
      nav_dashboard: "لوحة التحكم",
      nav_profiles: "الأوضاع",
      nav_websites: "المواقع والحزم",
      nav_apps: "التطبيقات",
      nav_protection: "الحماية وفك القفل",
      nav_schedules: "الجدول الزمني",
      nav_activity: "السجل الأمني",
      nav_settings: "الإعدادات",
      refresh: "مزامنة",
      locked_banner: "القفل نشط — تعديل الإعدادات وإلغاء التثبيت ومدير المهام وRegedit والتطبيقات غير المسموحة محجوبة عبر خدمة SYSTEM.",
      unlock_btn: "فك القفل",
      indefinite: "مفتوح",
      kpi_focus: "تركيز اليوم",
      kpi_streak: "السلسلة",
      kpi_streak_sub: "أيام متواصلة",
      kpi_blocked: "محاولات محجوبة",
      kpi_blocked_sub: "مشتتات تم إيقافها",
      kpi_domains: "النطاقات المسموحة",
      chart_title: "سجل التركيز لآخر 7 أيام",
      chart_sub: "دقائق يومياً",
      bundles_quick: "حزم الخدمات السريعة",
      bundles_sub: "تشمل نطاقات البث والـ API المخفية",
      create_profile: "إنشاء وضع تركيز جديد",
      profiles_hint: "التبديل بين أوضاع الامتحان الصارمة وأوضاع الدراسة",
      add: "إضافة",
      custom_domains: "المواقع المسموحة يدوياً",
      smart_bundles: "حزم الخدمات الذكية",
      browsers_title: "المتصفحات المحمية (سياسات HKLM)",
      browsers_sub: "تُطبّق على جميع الملفات والتصفح الخفي والضيف",
      allowed_apps: "التطبيقات المسموحة (مسار EXE دقيق)",
      allowed_apps_sub: "يُغلق كل ما عداها داخل جلسة المستخدم",
      browse: "استعراض",
      hard_block_title: "عمليات محظورة فوراً (تُنهى عبر SYSTEM)",
      hard_block_sub: "إنهاء فوري داخل Session 1",
      prefix_title: "مجلدات مسموحة بالكامل",
      hardening_title: "التحصين ضد التجاوز",
      hardening_badge: "محصّن على مستوى SYSTEM",
      unlock_title: "آلية فك القفل",
      unlock_sub: "مشفّرة عبر PBKDF2-HMAC-SHA256",
      unlock_mode_label: "وضع فك القفل النشط",
      unlock_mode_hint: "اختر مستوى الصعوبة المطلوب قبل انتهاء المؤقت",
      limits_count_label: "عدد النهايات المطلوبة لفك القفل",
      limits_count_hint: "حلّ N نهايات تحليلية مختلفة (مفصولة بفاصلة) لإلغاء القفل",
      limits_diff_label: "مستوى صعوبة النهايات",
      limits_diff_hint: "المستوى الصعب والشامل يستعمل نهايات مركبة (exp, ln, trig, جذور)",
      cooldown_label: "انتظار تصاعدي عند الخطأ",
      cooldown_hint: "تتضاعف مدة الانتظار: 30ث ← 60ث ← 120ث ← 300ث",
      set_password: "تعيين / تغيير كلمة المرور الرئيسية",
      save: "حفظ",
      sample_limit: "معاينة تحدي النهايات الرياضية",
      regenerate: "توليد سؤال آخر",
      add_schedule: "إضافة فترة تركيز مجدولة",
      schedule_hint: "تُطبّق الخدمة الجداول تلقائياً حتى بعد إعادة التشغيل",
      audit_title: "السجل الزمني للحماية والأحداث",
      export_json: "تصدير JSON",
      health_title: "صحة النظام وسلامة الملفات",
      updates_title: "التحديثات والنسخ الاحتياطي",
      github_releases: "إصدارات GitHub (تحديثات MSI)",
      github_releases_sub: "تحديث مباشر يحتفظ بكل الأوضاع والسجل",
      check_updates: "فحص التحديثات",
      backup_config: "تصدير / استيراد الإعدادات",
      backup_config_sub: "حفظ الأوضاع والحزم والجداول كملف JSON",
      export: "تصدير",
      import: "استيراد",
      diag_title: "التشخيص السريع",
      diag_sub: "فتح مجلد ProgramData الذي يحتوي السجلات",
      open_data_dir: "فتح المجلد",
      cancel: "إلغاء",
      verify_unlock: "تحقق وفك القفل",
    },
  };

  const VIEW_META = {
    dashboard: { en: ["Dashboard", "Zero-bypass Windows Service focus engine with multi-browser HKLM lockdown."], ar: ["لوحة التحكم", "محرك تركيز بصلاحيات SYSTEM مع حجب المتصفحات على مستوى سياسات HKLM."] },
    profiles: { en: ["Profiles", "Organize reusable focus modes with independent allowlists."], ar: ["الأوضاع", "أنشئ أوضاع تركيز متعددة لكل مادة أو امتحان."] },
    websites: { en: ["Websites & Bundles", "Exact domain allowlists plus smart bundles containing hidden CDN/API domains."], ar: ["المواقع والحزم", "إدارة النطاقات المسموحة والحزم الذكية التي تضمن عمل البث وتسجيل الدخول."] },
    apps: { en: ["Applications", "Strict executable path whitelist for Session 1."], ar: ["التطبيقات", "قائمة بيضاء صارمة بمسارات التطبيقات المسموح بتشغيلها."] },
    protection: { en: ["Hardening & Unlock", "Anti-bypass rules and cryptographic unlock friction."], ar: ["الحماية وفك القفل", "تحصين النظام ضد التجاوز وضبط آلية فك القفل."] },
    schedules: { en: ["Schedules", "Automated recurring lock blocks enforced even across reboots."], ar: ["الجدول الزمني", "فترات تركيز متكررة تُفرض تلقائياً حتى بعد إعادة تشغيل الحاسوب."] },
    activity: { en: ["Audit Log", "Tamper-evident record of locks, blocks, and unlock attempts."], ar: ["السجل الأمني", "سجل موثّق لجميع جلسات القفل والمحاولات المحجوبة."] },
    settings: { en: ["Settings", "System health, updates from GitHub Releases, and config backups."], ar: ["الإعدادات", "مراقبة حالة الخدمة والتحديث من GitHub والنسخ الاحتياطي."] },
  };

  const HARDENING_DEFS = [
    ["blockTaskMgr", "Block Task Manager", "Disables taskmgr.exe via registry & SYSTEM process guard", "حجب مدير المهام", "يمنع Task Manager عبر السجل وخدمة SYSTEM"],
    ["blockRegedit", "Block Registry Editor", "Prevents editing HKLM/HKCU policies during lock", "حجب محرر السجل (Regedit)", "يمنع تعديل السياسات أثناء القفل"],
    ["blockTerminals", "Block CMD / PowerShell / Terminal / WSL", "Closes all interactive shells in Session 1 (SSH stays online)", "حجب CMD وPowerShell وTerminal", "يغلق الطرفيات للمستخدم فقط دون المساس بـ SSH"],
    ["blockSettings", "Block Control Panel & Settings", "Prevents changing time, accounts, or startup apps", "حجب الإعدادات ولوحة التحكم", "يمنع تغيير الوقت أو الحسابات أو بدء التشغيل"],
    ["blockOtherBrowsers", "Block Non-Whitelisted Browsers", "Terminates Edge, Brave, Firefox, Zen, Opera, Vivaldi", "حجب المتصفحات الأخرى", "يُنهي Firefox وZen وOpera وEdge فوراً"],
    ["blockIncognitoAndDevTools", "Disable Incognito, Guest & DevTools", "Enforced via HKLM Chrome/Edge/Brave enterprise policy", "تعطيل التصفح الخفي وDevTools", "مفروض على مستوى محرك المتصفح عبر HKLM"],
    ["clockTamperProtection", "Anti-Clock-Skew Protection", "Monotonic uptime check defeats changing Windows clock", "الحماية من تغيير الوقت", "يعتمد على المؤقت الرتيب لإبطال التلاعب بالساعة"],
    ["persistAcrossReboot", "Persist Across Reboots", "AUTO_START SYSTEM service re-locks instantly on boot", "البقاء بعد إعادة التشغيل", "تعيد الخدمة فرض القفل فوراً بعد الإقلاع"],
    ["preventUninstallWhileLocked", "Anti-Uninstall Guard", "Blocks MSI uninstall & repair while a lock is active", "منع إلغاء التثبيت أثناء القفل", "يمنع إزالة البرنامج عبر MSI خلال جلسة التركيز"],
  ];

  const DEFAULT_PREVIEW_STATE = {
    version: "1.0.3",
    language: "en",
    isPreview: true,
    serviceConnected: true,
    serviceStatus: "Running (SYSTEM)",
    guardStatus: "Standby (Session 1)",
    hmacValid: true,
    selectedDurationMinutes: 90,
    lockState: {
      active: false,
      remainingSeconds: 0,
      totalSeconds: 5400,
      blockedToday: 27,
      profileName: "Study + AI + YouTube",
      unlockMode: "limits",
      cooldownUntilUtc: null,
    },
    activeProfileId: "study-ai-yt",
    hasPassword: true,
    stats: {
      focusMinutesToday: 220,
      streakDays: 12,
      blockedToday: 27,
      last7Days: [
        { day: "Thu", minutes: 145 },
        { day: "Fri", minutes: 190 },
        { day: "Sat", minutes: 240 },
        { day: "Sun", minutes: 160 },
        { day: "Mon", minutes: 210 },
        { day: "Tue", minutes: 175 },
        { day: "Wed", minutes: 220 },
      ],
    },
    bundles: [
      { id: "gemini", name: "Gemini & AI Studio", desc: "AI chat, MakerSuite & APIs", domains: ["gemini.google.com", "aistudio.google.com", "bard.google.com", "generativelanguage.googleapis.com", "alkalimakersuite-pa.clients6.google.com"] },
      { id: "google-core", name: "Google Auth & CDN", desc: "Sign-in, fonts & static assets", domains: ["accounts.google.com", "accounts.youtube.com", "myaccount.google.com", "gstatic.com", "fonts.googleapis.com", "fonts.gstatic.com", "googleusercontent.com", "lh3.googleusercontent.com", "apis.google.com", "clients2.google.com", "clients6.google.com", "content.googleapis.com", "waa-pa.clients6.google.com", "signaler-pa.clients6.google.com", "ogads-pa.clients6.google.com"] },
      { id: "youtube", name: "YouTube Full", desc: "Video streaming, thumbnails & API", domains: ["youtube.com", "youtu.be", "googlevideo.com", "ytimg.com", "ggpht.com", "youtubei.googleapis.com", "youtube.googleapis.com", "jnn-pa.googleapis.com", "youtube-nocookie.com"] },
      { id: "github", name: "GitHub", desc: "Repos, releases & raw assets", domains: ["github.com", "githubusercontent.com", "githubassets.com"] },
      { id: "wikipedia", name: "Wikipedia", desc: "Encyclopedia & Wikimedia media", domains: ["wikipedia.org", "wikimedia.org"] },
      { id: "khan", name: "Khan Academy", desc: "Lessons & static assets", domains: ["khanacademy.org", "kastatic.org"] },
    ],
    profiles: [
      { id: "study-ai-yt", name: "Study + AI + YouTube", description: "Daily study mode with Gemini, YouTube lectures & course portal.", defaultDurationMinutes: 90, enabledBundles: ["gemini", "google-core", "youtube"], customDomains: ["ayoub314.vercel.app"] },
      { id: "pure-exam", name: "Pure Exam Mode", description: "Zero YouTube. Only Gemini AI & course site allowed.", defaultDurationMinutes: 120, enabledBundles: ["gemini", "google-core"], customDomains: ["ayoub314.vercel.app"] },
      { id: "deep-build", name: "Deep Coding", description: "AI Studio + GitHub docs for focused engineering.", defaultDurationMinutes: 120, enabledBundles: ["gemini", "google-core", "github"], customDomains: [] },
    ],
    browsers: { chrome: true, edge: true, brave: true },
    allowedApps: [
      "C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe",
      "C:\\Program Files (x86)\\Foxit Software\\Foxit PDF Editor\\FoxitPDFEditor.exe",
      "C:\\Users\\user\\AppData\\Local\\Google\\Gemini\\Gemini.exe",
      "C:\\Users\\user\\AppData\\Local\\Programs\\Obsidian\\Obsidian.exe",
    ],
    allowedPrefixes: [
      "C:\\Program Files (x86)\\Foxit Software\\Foxit PDF Editor\\",
      "C:\\Program Files (x86)\\Microsoft\\EdgeWebView\\Application\\",
      "C:\\Program Files\\Microsoft\\EdgeWebView\\Application\\",
    ],
    hardBlockedNames: ["taskmgr.exe", "regedit.exe", "cmd.exe", "powershell.exe", "pwsh.exe", "wt.exe", "mmc.exe", "control.exe", "systemsettings.exe", "msedge.exe", "zen.exe", "firefox.exe", "brave.exe", "opera.exe", "vivaldi.exe", "discord.exe", "telegram.exe", "whatsapp.exe", "spotify.exe", "steam.exe", "robloxplayerbeta.exe", "code.exe", "cursor.exe"],
    hardening: {
      blockTaskMgr: true,
      blockRegedit: true,
      blockTerminals: true,
      blockSettings: true,
      blockOtherBrowsers: true,
      blockIncognitoAndDevTools: true,
      clockTamperProtection: true,
      persistAcrossReboot: true,
      preventUninstallWhileLocked: true,
      exponentialCooldown: true,
      limitsRequiredCount: 2,
      limitsDifficulty: "hard",
    },
    unlockMode: "limits",
    schedules: [
      { id: "s1", name: "Morning Deep Study", start: "08:00", end: "11:30", days: [1, 2, 3, 4, 5, 6], profileId: "study-ai-yt", enabled: true },
      { id: "s2", name: "Evening Exam Sprint", start: "17:00", end: "19:30", days: [1, 2, 3, 4, 5], profileId: "pure-exam", enabled: false },
    ],
    logs: [
      { ts: "14:31:04", type: "block", msg: "Terminated msedge.exe (PID 9144) in Session 1" },
      { ts: "14:22:18", type: "block", msg: "Terminated discord.exe (PID 5320) in Session 1" },
      { ts: "13:46:26", type: "unlock", msg: "Session unlocked via Math Limits Challenge (clean policy restore)" },
      { ts: "11:57:38", type: "lock", msg: "Lock activated — Profile: Study + AI + YouTube (30 domains)" },
      { ts: "11:57:39", type: "warn", msg: "HKLM policies enforced across Chrome, Edge, Brave" },
    ],
    sampleLimit: { prompt: "lim (x→0) [ (e^(2x) - 1 - 2x) / x² ] = ?", answer: "2" },
    activeUnlockChallenge: null,
  };

  let state = JSON.parse(JSON.stringify(DEFAULT_PREVIEW_STATE));
  let currentView = "dashboard";
  let toastTimer = null;

  const isWebView2 = !!(window.chrome && window.chrome.webview);

  function send(type, payload = {}) {
    if (isWebView2) {
      window.chrome.webview.postMessage({ type, payload });
    } else {
      handleLocalPreviewAction(type, payload);
    }
  }

  function showToast(msg) {
    const el = document.getElementById("toast");
    el.textContent = msg;
    el.classList.add("show");
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => el.classList.remove("show"), 2600);
  }

  function activeProfile() {
    return state.profiles.find((p) => p.id === state.activeProfileId) || state.profiles[0];
  }

  function effectiveDomainCount(profile) {
    if (!profile) return 0;
    const set = new Set(profile.customDomains || []);
    for (const bid of profile.enabledBundles || []) {
      const b = state.bundles.find((x) => x.id === bid);
      if (b) b.domains.forEach((d) => set.add(d));
    }
    return set.size;
  }

  function fmtDur(totalSec) {
    totalSec = Math.max(0, Math.floor(totalSec));
    const h = Math.floor(totalSec / 3600);
    const m = Math.floor((totalSec % 3600) / 60);
    const s = totalSec % 60;
    if (h > 0) return `${String(h).padStart(2, "0")}:${String(m).padStart(2, "0")}:${String(s).padStart(2, "0")}`;
    return `${String(m).padStart(2, "0")}:${String(s).padStart(2, "0")}`;
  }

  function applyLanguage() {
    const lang = state.language === "ar" ? "ar" : "en";
    document.documentElement.lang = lang;
    document.documentElement.dir = lang === "ar" ? "rtl" : "ltr";
    document.querySelectorAll(".lang-btn").forEach((b) => b.classList.toggle("active", b.dataset.lang === lang));
    const dict = I18N[lang];
    document.querySelectorAll("[data-i18n]").forEach((el) => {
      const k = el.getAttribute("data-i18n");
      if (dict[k]) el.textContent = dict[k];
    });
    const meta = VIEW_META[currentView]?.[lang] || VIEW_META.dashboard[lang];
    document.getElementById("viewTitle").textContent = meta[0];
    document.getElementById("viewSubtitle").textContent = meta[1];
    renderUpdateButtons();
  }

  function render() {
    const locked = !!state.lockState?.active;
    const prof = activeProfile();
    const ar = state.language === "ar";

    // Service pill
    const pill = document.getElementById("servicePill");
    const pillText = document.getElementById("servicePillText");
    pill.className = "service-pill" + (locked ? " locked" : state.serviceConnected ? "" : " warn");
    pillText.textContent = locked
      ? (ar ? "القفل نشط • SYSTEM" : "LOCK ACTIVE • SYSTEM")
      : state.serviceConnected
        ? (ar ? "خدمة SYSTEM جاهزة" : "SYSTEM Service Active")
        : (ar ? "وضع المعاينة" : "Standalone Mode");

    document.getElementById("verTag").textContent = `v${state.version || "1.0.0"} • win-x64`;
    document.getElementById("lockedBanner").classList.toggle("show", locked);

    // Top CTA
    document.getElementById("btnTopLock").disabled = locked;
    document.getElementById("btnTopLockText").textContent = locked
      ? (ar ? "مقفل الآن" : "Shield Active")
      : (ar ? "تفعيل القفل" : "Lock In");

    // Shield Card
    const shieldCard = document.getElementById("shieldCard");
    shieldCard.classList.toggle("is-locked", locked);
    const circ = 2 * Math.PI * 65; // ~408.4
    const ring = document.getElementById("ringProgress");
    if (locked) {
      const rem = state.lockState.remainingSeconds || 0;
      const tot = state.lockState.totalSeconds || 1;
      document.getElementById("ringStatus").textContent = ar ? "محمي" : "LOCKED";
      document.getElementById("ringTime").textContent = rem > 0 ? fmtDur(rem) : (ar ? "مفتوح" : "OPEN");
      document.getElementById("ringSub").textContent = rem > 0 ? (ar ? "الوقت المتبقي" : "Remaining") : (ar ? "بدون مؤقت" : "Until unlocked");
      const frac = rem > 0 ? Math.min(1, rem / tot) : 1;
      ring.style.strokeDashoffset = String(circ * (1 - frac));
      document.getElementById("heroHeadline").textContent = ar ? "وضع التركيز العميق مُفعّل" : "Deep Focus Shield Engaged";
      document.getElementById("btnEngage").style.display = "none";
      document.getElementById("btnOpenUnlock").style.display = "inline-flex";
    } else {
      const mins = state.selectedDurationMinutes || 0;
      document.getElementById("ringStatus").textContent = ar ? "جاهز" : "READY";
      document.getElementById("ringTime").textContent = mins > 0 ? fmtDur(mins * 60) : (ar ? "مفتوح" : "OPEN");
      document.getElementById("ringSub").textContent = mins > 0 ? (ar ? "المدة المختارة" : "Selected duration") : (ar ? "يُفك بالتحدي" : "Manual unlock");
      ring.style.strokeDashoffset = String(circ * 0.25);
      document.getElementById("heroHeadline").textContent = ar ? "جاهز للدخول في تركيز عميق" : "Ready to enter Deep Focus";
      document.getElementById("btnEngage").style.display = "inline-flex";
      document.getElementById("btnEngageText").textContent = ar ? "تفعيل درع التركيز" : "Engage Focus Shield";
      document.getElementById("btnOpenUnlock").style.display = "none";
    }

    document.getElementById("heroProfileChip").textContent = `${ar ? "الوضع" : "Profile"}: ${prof?.name || "-"}`;
    const uLabels = {
      limits: ar ? "تحدي النهايات" : "Limits Challenge",
      password: ar ? "كلمة المرور" : "Password",
      typing: ar ? "كتابة نص صارم" : "Typing Friction",
      timer: ar ? "مؤقت مجمد" : "Frozen Timer",
    };
    document.getElementById("heroUnlockChip").textContent = `${ar ? "فك القفل" : "Unlock"}: ${uLabels[state.unlockMode] || state.unlockMode}`;

    document.querySelectorAll("#durationPresets .pill-btn").forEach((b) => {
      b.classList.toggle("active", Number(b.dataset.min) === Number(state.selectedDurationMinutes));
      b.disabled = locked;
    });

    // KPIs
    const fMin = state.stats?.focusMinutesToday || 0;
    document.getElementById("kpiFocus").textContent = `${Math.floor(fMin / 60)}h ${fMin % 60}m`;
    document.getElementById("kpiFocusFoot").textContent = state.stats?.focusDeltaText || (ar ? "جلسات اليوم المسجلة" : "Logged today");
    document.getElementById("kpiStreak").textContent = `${state.stats?.streakDays || 0}d`;
    document.getElementById("kpiBlocked").textContent = String(state.stats?.blockedToday || 0);
    document.getElementById("kpiDomains").textContent = String(effectiveDomainCount(prof));
    const activeBrowsers = Object.entries(state.browsers || {}).filter(([, v]) => v).map(([k]) => k[0].toUpperCase() + k.slice(1));
    document.getElementById("kpiBrowsersFoot").textContent = activeBrowsers.join(" • ") || "None";

    // Chart
    const days = state.stats?.last7Days || [];
    const maxM = Math.max(60, ...days.map((d) => d.minutes));
    document.getElementById("focusChart").innerHTML = days.map((d, i) => {
      const pct = Math.max(6, Math.round((d.minutes / maxM) * 100));
      return `<div class="bar-col" title="${d.day}: ${d.minutes}m">
        <div class="bar-track"><div class="bar-fill ${i === days.length - 1 ? "today" : ""}" style="height:${pct}%"></div></div>
        <span class="bar-day">${d.day}</span>
      </div>`;
    }).join("");

    // Quick Bundles
    document.getElementById("quickBundles").innerHTML = (state.bundles || []).map((b) => {
      const on = (prof?.enabledBundles || []).includes(b.id);
      return `<div class="bundle-item ${on ? "enabled" : ""}" data-bundle="${b.id}">
        <div class="bundle-info">
          <strong>${escapeHtml(b.name)}</strong>
          <small>${b.domains.length} ${ar ? "نطاقات" : "hosts"}</small>
        </div>
        <label class="toggle"><input type="checkbox" ${on ? "checked" : ""} ${locked ? "disabled" : ""} data-bundle-chk="${b.id}" /><span class="toggle-slider"></span></label>
      </div>`;
    }).join("");

    // Profiles view
    document.getElementById("profilesGrid").innerHTML = (state.profiles || []).map((p) => {
      const sel = p.id === state.activeProfileId;
      return `<div class="card profile-card ${sel ? "selected" : ""}" data-profile="${p.id}">
        <div style="display:flex;justify-content:space-between;align-items:center;gap:8px;">
          <h3 style="font-size:15px;">${escapeHtml(p.name)}</h3>
          ${sel ? `<span class="chip green">${ar ? "نشط" : "Active"}</span>` : ""}
        </div>
        <p style="font-size:12.5px;color:var(--text-muted);">${escapeHtml(p.description || "")}</p>
        <div style="display:flex;gap:6px;flex-wrap:wrap;">
          <span class="chip muted">${effectiveDomainCount(p)} ${ar ? "نطاق" : "domains"}</span>
          <span class="chip muted">${(p.enabledBundles || []).length} ${ar ? "حزم" : "bundles"}</span>
          <span class="chip muted">${p.defaultDurationMinutes}m</span>
        </div>
        <div style="display:flex;gap:8px;margin-top:auto;">
          <button class="btn btn-secondary btn-sm" style="flex:1;" ${locked ? "disabled" : ""} data-select-profile="${p.id}">${sel ? (ar ? "محدد" : "Selected") : (ar ? "تفعيل" : "Use Profile")}</button>
          ${state.profiles.length > 1 ? `<button class="btn btn-danger btn-sm" ${locked ? "disabled" : ""} data-delete-profile="${p.id}">✕</button>` : ""}
        </div>
      </div>`;
    }).join("");

    // Websites view
    const customDomains = prof?.customDomains || [];
    document.getElementById("customDomainCount").textContent = `${customDomains.length} ${ar ? "نطاقات" : "entries"}`;
    document.getElementById("newDomainInput").disabled = locked;
    document.getElementById("btnAddDomain").disabled = locked;
    document.getElementById("domainsList").innerHTML = customDomains.length
      ? customDomains.map((d) => `<div class="list-row">
          <div class="list-row-main"><div class="title">${escapeHtml(d)}</div><div class="sub">${ar ? "نطاق مخصص — يشمل النطاقات الفرعية" : "Custom host — matches all subdomains"}</div></div>
          <button class="btn btn-danger btn-sm" ${locked ? "disabled" : ""} data-rm-domain="${escapeHtml(d)}">${ar ? "حذف" : "Remove"}</button>
        </div>`).join("")
      : `<div class="empty-state">${ar ? "لا توجد مواقع مخصصة في هذا الوضع." : "No custom domains in this profile yet."}</div>`;

    document.getElementById("bundlesDetailList").innerHTML = (state.bundles || []).map((b) => {
      const on = (prof?.enabledBundles || []).includes(b.id);
      return `<div class="list-row" style="flex-direction:column;align-items:stretch;">
        <div style="display:flex;justify-content:space-between;align-items:center;gap:12px;">
          <div><strong style="font-size:13.5px;">${escapeHtml(b.name)}</strong><div class="sub" style="font-size:11.5px;color:var(--text-muted);">${escapeHtml(b.desc)}</div></div>
          <label class="toggle"><input type="checkbox" ${on ? "checked" : ""} ${locked ? "disabled" : ""} data-bundle-chk="${b.id}" /><span class="toggle-slider"></span></label>
        </div>
        <div class="domain-chips">${b.domains.slice(0, 6).map((d) => `<span class="domain-chip">${escapeHtml(d)}</span>`).join("")}${b.domains.length > 6 ? `<span class="domain-chip">+${b.domains.length - 6} more</span>` : ""}</div>
      </div>`;
    }).join("");

    // Browsers
    const browserNames = [
      ["chrome", "Google Chrome", "HKLM\\SOFTWARE\\Policies\\Google\\Chrome"],
      ["edge", "Microsoft Edge", "HKLM\\SOFTWARE\\Policies\\Microsoft\\Edge"],
      ["brave", "Brave Browser", "HKLM\\SOFTWARE\\Policies\\BraveSoftware\\Brave"],
    ];
    document.getElementById("browserToggles").innerHTML = browserNames.map(([k, title, sub]) => {
      const on = !!state.browsers?.[k];
      return `<div class="list-row">
        <div class="list-row-main"><div class="title" style="font-family:var(--font-sans);">${title}</div><div class="sub">${sub}</div></div>
        <label class="toggle"><input type="checkbox" ${on ? "checked" : ""} ${locked ? "disabled" : ""} data-browser="${k}" /><span class="toggle-slider"></span></label>
      </div>`;
    }).join("");

    // Apps
    document.getElementById("newAppInput").disabled = locked;
    document.getElementById("btnAddApp").disabled = locked;
    document.getElementById("btnBrowseApp").disabled = locked;
    document.getElementById("allowedAppsList").innerHTML = (state.allowedApps || []).map((a) => `<div class="list-row">
      <div class="list-row-main"><div class="title">${escapeHtml(a)}</div></div>
      <button class="btn btn-danger btn-sm" ${locked ? "disabled" : ""} data-rm-app="${escapeHtml(a)}">✕</button>
    </div>`).join("");
    document.getElementById("hardBlockChips").innerHTML = (state.hardBlockedNames || []).map((n) => `<span class="domain-chip">${escapeHtml(n)}</span>`).join("");
    document.getElementById("prefixList").innerHTML = (state.allowedPrefixes || []).map((p) => `<div class="list-row"><div class="list-row-main"><div class="title">${escapeHtml(p)}</div></div></div>`).join("");

    // Hardening
    document.getElementById("hardeningRows").innerHTML = HARDENING_DEFS.map(([k, tEn, dEn, tAr, dAr]) => {
      const on = !!state.hardening?.[k];
      return `<div class="setting-row">
        <div><strong>${ar ? tAr : tEn}</strong><small>${ar ? dAr : dEn}</small></div>
        <label class="toggle"><input type="checkbox" ${on ? "checked" : ""} ${locked ? "disabled" : ""} data-harden="${k}" /><span class="toggle-slider"></span></label>
      </div>`;
    }).join("");

    document.getElementById("unlockModeSelect").value = state.unlockMode || "limits";
    document.getElementById("unlockModeSelect").disabled = locked;
    document.getElementById("limitsCountSelect").value = String(state.hardening?.limitsRequiredCount || 2);
    document.getElementById("limitsCountSelect").disabled = locked;
    document.getElementById("limitsDiffSelect").value = state.hardening?.limitsDifficulty || "hard";
    document.getElementById("limitsDiffSelect").disabled = locked;
    document.getElementById("chkExponentialCooldown").checked = !!state.hardening?.exponentialCooldown;
    document.getElementById("chkExponentialCooldown").disabled = locked;
    document.getElementById("newPasswordInput").disabled = locked;
    document.getElementById("btnSavePassword").disabled = locked;
    document.getElementById("passwordStateText").textContent = state.hasPassword
      ? (ar ? "كلمة المرور معيّنة ومشفرة بـ PBKDF2-HMAC-SHA256." : "Master password is set (PBKDF2-HMAC-SHA256, 210,000 iterations).")
      : (ar ? "لم يتم تعيين كلمة مرور بعد." : "No master password configured yet.");
    document.getElementById("limitPreviewBox").textContent = state.sampleLimit?.prompt || "lim (x→0) [ sin(3x) / x ] = ?";

    // Schedules
    document.getElementById("schedProfile").innerHTML = (state.profiles || []).map((p) => `<option value="${p.id}">${escapeHtml(p.name)}</option>`).join("");
    const dayLabels = ar ? ["ح", "ن", "ث", "ر", "خ", "ج", "س"] : ["S", "M", "T", "W", "T", "F", "S"];
    document.getElementById("schedulesList").innerHTML = (state.schedules || []).map((s) => {
      const sp = state.profiles.find((p) => p.id === s.profileId);
      return `<div class="list-row">
        <div class="list-row-main">
          <div class="title" style="font-family:var(--font-sans);">${escapeHtml(s.name)}</div>
          <div class="sub">${s.start} – ${s.end} • ${escapeHtml(sp?.name || "-")}</div>
        </div>
        <div class="day-pills">${dayLabels.map((dl, idx) => `<span class="day-pill ${(s.days || []).includes(idx) ? "on" : ""}">${dl}</span>`).join("")}</div>
        <label class="toggle"><input type="checkbox" ${s.enabled ? "checked" : ""} ${locked ? "disabled" : ""} data-sched-toggle="${s.id}" /><span class="toggle-slider"></span></label>
        <button class="btn btn-danger btn-sm" ${locked ? "disabled" : ""} data-sched-del="${s.id}">✕</button>
      </div>`;
    }).join("");

    // Logs
    document.getElementById("logsList").innerHTML = (state.logs || []).map((l) => `<div class="list-row">
      <span class="log-badge ${l.type || "lock"}">${escapeHtml(l.type || "info")}</span>
      <div class="list-row-main"><div class="title" style="font-family:var(--font-sans);font-size:12.5px;">${escapeHtml(l.msg)}</div></div>
      <span style="font-family:var(--font-mono);font-size:11.5px;color:var(--text-dim);">${escapeHtml(l.ts || "")}</span>
    </div>`).join("");

    // Health
    document.getElementById("integrityChip").textContent = state.hmacValid ? (ar ? "توقيع HMAC سليم" : "HMAC Verified") : (ar ? "تحذير سلامة" : "Tamper Alert");
    document.getElementById("healthGrid").innerHTML = [
      ["Windows Service", state.serviceStatus || "Running (SYSTEM)"],
      ["Session 1 Guard", state.guardStatus || "Standby"],
      ["Policy Engine", "HKLM URLAllowlist"],
      ["DACL Protection", "SYSTEM-Only Write / Key"],
      ["Config Integrity", state.hmacValid ? "SHA-256 HMAC OK" : "Check Needed"],
      ["Update Channel", "GitHub Releases"],
    ].map(([k, v]) => `<div class="kpi-card"><div class="kpi-label"><span>${k}</span></div><div style="font-size:13.5px;font-weight:700;color:#e0f2fe;margin-top:6px;font-family:var(--font-mono);">${escapeHtml(v)}</div></div>`).join("");

    renderUpdateButtons();
    applyLanguage();
  }

  function renderUpdateButtons() {
    const ar = state.language === "ar";
    const info = state.updateInfo && state.updateInfo.version ? state.updateInfo : null;
    const locked = !!state.lockState?.active;
    const topBtn = document.getElementById("btnUpdateTop");
    const topTxt = document.getElementById("btnUpdateTopText");
    const setBtn = document.getElementById("btnInstallUpdate");
    const setTxt = document.getElementById("btnInstallUpdateText");
    const sub = document.getElementById("updateStatusSub");

    if (!info) {
      topBtn.style.display = "none";
      setBtn.style.display = "none";
      return;
    }

    const sizeMb = info.sizeBytes ? ` (${(info.sizeBytes / 1048576).toFixed(1)} MB)` : "";
    const label = info.installing
      ? (ar ? "جاري التحديث..." : "Downloading...")
      : (ar ? `تحديث ${info.tag}` : `Update ${info.tag}`);

    topBtn.style.display = "inline-flex";
    topBtn.disabled = !!info.installing || locked;
    topTxt.textContent = label;

    setBtn.style.display = "inline-flex";
    setBtn.disabled = !!info.installing || locked;
    setTxt.textContent = label;

    if (sub) {
      sub.textContent = ar
        ? `تحديث جديد متاح: ${info.tag}${sizeMb} — يُحمّل ويُتحقق بـ SHA-256 تلقائياً`
        : `New release available: ${info.tag}${sizeMb} — verified with SHA-256`;
    }
  }

  function escapeHtml(str) {
    return String(str ?? "")
      .replaceAll("&", "&amp;")
      .replaceAll("<", "&lt;")
      .replaceAll(">", "&gt;")
      .replaceAll('"', "&quot;");
  }

  function openUnlockModal() {
    if (isWebView2) {
      send("prepareUnlock");
    } else {
      state.activeUnlockChallenge = state.unlockMode === "typing"
        ? { mode: "typing", prompt: "I choose deep focus over fleeting distraction right now.", expected: "I choose deep focus over fleeting distraction right now." }
        : state.unlockMode === "password"
          ? { mode: "password", prompt: "Enter your master password to unlock AegisLock." }
          : state.unlockMode === "timer"
            ? { mode: "timer", prompt: "Frozen Timer Mode is active. Unlock is disabled until countdown hits 00:00:00." }
            : { mode: "limits", prompt: state.sampleLimit.prompt, expected: state.sampleLimit.answer };
      showUnlockChallengeModal(state.activeUnlockChallenge);
    }
  }

  function showUnlockChallengeModal(ch) {
    const modal = document.getElementById("unlockModal");
    const box = document.getElementById("unlockChallengeBox");
    const wrap = document.getElementById("unlockInputWrap");
    const err = document.getElementById("unlockError");
    const btn = document.getElementById("btnConfirmUnlock");
    err.textContent = "";
    box.style.whiteSpace = "pre-line";
    box.style.textAlign = ch.mode === "limits" ? "left" : "center";
    box.textContent = ch.prompt || "Verification required";
    btn.disabled = ch.mode === "timer" || (ch.cooldownSecondsRemaining || 0) > 0;

    if (ch.cooldownSecondsRemaining > 0) {
      err.textContent = `Cooldown active — wait ${ch.cooldownSecondsRemaining}s.`;
    }

    if (ch.mode === "timer") {
      wrap.innerHTML = "";
    } else if (ch.mode === "password") {
      wrap.innerHTML = `<input class="input" id="unlockAnswerInput" type="password" placeholder="Master password" style="width:100%;" />`;
    } else {
      const reqN = ch.requiredCount || 1;
      const ph = ch.mode === "limits"
        ? (reqN > 1 ? `Exact answers separated by commas (e.g. 4, 12)` : "Exact answer (e.g. 2)")
        : "Type phrase exactly (paste disabled)";
      wrap.innerHTML = `<input class="input mono" id="unlockAnswerInput" type="text" autocomplete="off" placeholder="${ph}" style="width:100%;" />`;
      setTimeout(() => {
        const inp = document.getElementById("unlockAnswerInput");
        if (inp && ch.mode === "typing") inp.addEventListener("paste", (e) => e.preventDefault());
      }, 20);
    }
    modal.classList.add("open");
    setTimeout(() => document.getElementById("unlockAnswerInput")?.focus(), 40);
  }

  // Browser preview simulator (when opened outside WebView2)
  function handleLocalPreviewAction(type, payload) {
    const prof = activeProfile();
    if (type === "setLanguage") { state.language = payload.lang; render(); }
    else if (type === "setDuration") { state.selectedDurationMinutes = payload.minutes; render(); }
    else if (type === "toggleBundle") {
      const idx = prof.enabledBundles.indexOf(payload.bundleId);
      if (idx >= 0) prof.enabledBundles.splice(idx, 1); else prof.enabledBundles.push(payload.bundleId);
      showToast(`Bundle updated (${effectiveDomainCount(prof)} domains)`);
      render();
    }
    else if (type === "addDomain") {
      if (!prof.customDomains.includes(payload.domain)) prof.customDomains.push(payload.domain);
      showToast(`Added ${payload.domain}`);
      render();
    }
    else if (type === "removeDomain") {
      prof.customDomains = prof.customDomains.filter((d) => d !== payload.domain);
      render();
    }
    else if (type === "lock") {
      state.lockState = { active: true, remainingSeconds: (state.selectedDurationMinutes || 0) * 60, totalSeconds: (state.selectedDurationMinutes || 90) * 60, blockedToday: state.stats.blockedToday, profileName: prof.name, unlockMode: state.unlockMode };
      showToast("Preview: Shield Engaged");
      render();
    }
    else if (type === "verifyUnlock") {
      state.lockState.active = false;
      document.getElementById("unlockModal").classList.remove("open");
      showToast("Preview: Shield Unlocked");
      render();
    }
    else if (type === "newSampleLimit") {
      const samples = [
        { prompt: "lim (x→0) [ (e^(2x) - 1 - 2x) / x² ] = ?", answer: "2" },
        { prompt: "lim (x→0) [ (1 - cos(4x)) / x² ] = ?", answer: "8" },
        { prompt: "lim (x→0) [ sin(5x) / x ] = ?", answer: "5" },
        { prompt: "lim (x→+∞) [ (3x² + 7x - 1) / (x² + 2) ] = ?", answer: "3" },
      ];
      state.sampleLimit = samples[(samples.findIndex((s) => s.prompt === state.sampleLimit.prompt) + 1) % samples.length];
      render();
    }
    else if (type === "setUnlockMode") { state.unlockMode = payload.mode; render(); }
    else if (type === "setLimitsCount") { state.hardening.limitsRequiredCount = payload.count; render(); }
    else if (type === "setLimitsDifficulty") { state.hardening.limitsDifficulty = payload.difficulty; render(); }
    else if (type === "toggleHardening") { state.hardening[payload.key] = payload.value; render(); }
    else if (type === "toggleBrowser") { state.browsers[payload.browser] = payload.value; render(); }
    else if (type === "selectProfile") { state.activeProfileId = payload.profileId; render(); }
    else if (type === "addProfile") {
      const id = "prof-" + Date.now();
      state.profiles.push({ id, name: payload.name, description: "Custom focus profile.", defaultDurationMinutes: 90, enabledBundles: payload.copy ? [...prof.enabledBundles] : ["google-core"], customDomains: payload.copy ? [...prof.customDomains] : [] });
      state.activeProfileId = id;
      render();
    }
    else if (type === "deleteProfile") {
      state.profiles = state.profiles.filter((p) => p.id !== payload.profileId);
      if (state.activeProfileId === payload.profileId) state.activeProfileId = state.profiles[0]?.id;
      render();
    }
    else {
      showToast(`Action queued: ${type}`);
    }
  }

  // Receive messages from .NET WebView2 host
  if (isWebView2) {
    window.chrome.webview.addEventListener("message", (event) => {
      const msg = event.data;
      if (!msg || !msg.type) return;
      if (msg.type === "state") {
        state = Object.assign({}, state, msg.payload);
        render();
      } else if (msg.type === "toast") {
        showToast(msg.payload?.message || "");
      } else if (msg.type === "unlockChallenge") {
        showUnlockChallengeModal(msg.payload);
      } else if (msg.type === "unlockResult") {
        if (msg.payload?.ok) {
          document.getElementById("unlockModal").classList.remove("open");
          showToast(msg.payload.message || "Unlocked!");
        } else {
          document.getElementById("unlockError").textContent = msg.payload?.message || "Incorrect answer.";
        }
      } else if (msg.type === "pickedApp" && msg.payload?.path) {
        document.getElementById("newAppInput").value = msg.payload.path;
      } else if (msg.type === "updateAvailable") {
        state.updateInfo = msg.payload && msg.payload.version ? msg.payload : null;
        renderUpdateButtons();
      }
    });
  }

  // Wire events
  document.getElementById("navMenu").addEventListener("click", (e) => {
    const btn = e.target.closest(".nav-item");
    if (!btn) return;
    currentView = btn.dataset.view;
    document.querySelectorAll(".nav-item").forEach((n) => n.classList.toggle("active", n === btn));
    document.querySelectorAll(".view").forEach((v) => v.classList.toggle("active", v.id === `view-${currentView}`));
    applyLanguage();
  });

  document.querySelectorAll(".lang-btn").forEach((b) => b.addEventListener("click", () => send("setLanguage", { lang: b.dataset.lang })));
  document.getElementById("btnRefresh").addEventListener("click", () => send("getState"));
  document.getElementById("btnTopLock").addEventListener("click", () => send("lock", { durationMinutes: state.selectedDurationMinutes }));
  document.getElementById("btnEngage").addEventListener("click", () => send("lock", { durationMinutes: state.selectedDurationMinutes }));
  document.getElementById("btnOpenUnlock").addEventListener("click", openUnlockModal);
  document.getElementById("btnBannerUnlock").addEventListener("click", openUnlockModal);
  document.getElementById("btnCancelUnlock").addEventListener("click", () => document.getElementById("unlockModal").classList.remove("open"));
  document.getElementById("btnConfirmUnlock").addEventListener("click", () => {
    const val = document.getElementById("unlockAnswerInput")?.value || "";
    send("verifyUnlock", { answer: val });
  });

  document.getElementById("durationPresets").addEventListener("click", (e) => {
    const b = e.target.closest(".pill-btn");
    if (!b || b.disabled) return;
    send("setDuration", { minutes: Number(b.dataset.min) });
  });

  document.body.addEventListener("change", (e) => {
    const el = e.target;
    if (el.dataset.bundleChk) send("toggleBundle", { bundleId: el.dataset.bundleChk, enabled: el.checked });
    else if (el.dataset.browser) send("toggleBrowser", { browser: el.dataset.browser, value: el.checked });
    else if (el.dataset.harden) send("toggleHardening", { key: el.dataset.harden, value: el.checked });
    else if (el.dataset.schedToggle) send("toggleSchedule", { id: el.dataset.schedToggle, enabled: el.checked });
  });

  document.body.addEventListener("click", (e) => {
    const t = e.target;
    if (t.dataset.rmDomain) send("removeDomain", { domain: t.dataset.rmDomain });
    else if (t.dataset.rmApp) send("removeApp", { path: t.dataset.rmApp });
    else if (t.dataset.selectProfile) send("selectProfile", { profileId: t.dataset.selectProfile });
    else if (t.dataset.deleteProfile) send("deleteProfile", { profileId: t.dataset.deleteProfile });
    else if (t.dataset.schedDel) send("deleteSchedule", { id: t.dataset.schedDel });
  });

  document.getElementById("btnAddDomain").addEventListener("click", () => {
    const inp = document.getElementById("newDomainInput");
    const v = inp.value.trim();
    if (!v) return;
    send("addDomain", { domain: v });
    inp.value = "";
  });

  document.getElementById("btnAddApp").addEventListener("click", () => {
    const inp = document.getElementById("newAppInput");
    const v = inp.value.trim();
    if (!v) return;
    send("addApp", { path: v });
    inp.value = "";
  });

  document.getElementById("btnBrowseApp").addEventListener("click", () => send("browseApp"));
  document.getElementById("btnAddProfile").addEventListener("click", () => {
    const inp = document.getElementById("newProfileName");
    const name = inp.value.trim();
    if (!name) return;
    send("addProfile", { name, copy: document.getElementById("newProfileBase").value === "copy" });
    inp.value = "";
  });

  document.getElementById("unlockModeSelect").addEventListener("change", (e) => send("setUnlockMode", { mode: e.target.value }));
  document.getElementById("limitsCountSelect").addEventListener("change", (e) => send("setLimitsCount", { count: Number(e.target.value) }));
  document.getElementById("limitsDiffSelect").addEventListener("change", (e) => send("setLimitsDifficulty", { difficulty: e.target.value }));
  document.getElementById("chkExponentialCooldown").addEventListener("change", (e) => send("toggleHardening", { key: "exponentialCooldown", value: e.target.checked }));
  document.getElementById("btnSavePassword").addEventListener("click", () => {
    const inp = document.getElementById("newPasswordInput");
    if (inp.value.length < 6) return showToast("Password must be at least 6 characters.");
    send("setPassword", { password: inp.value });
    inp.value = "";
  });
  document.getElementById("btnNewSampleLimit").addEventListener("click", () => send("newSampleLimit"));
  document.getElementById("btnAddSchedule").addEventListener("click", () => {
    const name = document.getElementById("schedName").value.trim();
    if (!name) return;
    send("addSchedule", {
      name,
      start: document.getElementById("schedStart").value,
      end: document.getElementById("schedEnd").value,
      profileId: document.getElementById("schedProfile").value,
      days: [1, 2, 3, 4, 5, 6],
    });
    document.getElementById("schedName").value = "";
  });
  document.getElementById("btnExportLogs").addEventListener("click", () => send("exportLogs"));
  document.getElementById("btnCheckUpdates").addEventListener("click", () => send("checkUpdates"));
  document.getElementById("btnUpdateTop").addEventListener("click", () => send("installUpdate"));
  document.getElementById("btnInstallUpdate").addEventListener("click", () => send("installUpdate"));
  document.getElementById("btnExportCfg").addEventListener("click", () => send("exportConfig"));
  document.getElementById("btnImportCfg").addEventListener("click", () => send("importConfig"));
  document.getElementById("btnOpenLogs").addEventListener("click", () => send("openDataDir"));

  // Local countdown tick
  setInterval(() => {
    if (state.lockState?.active && state.lockState.remainingSeconds > 0) {
      state.lockState.remainingSeconds = Math.max(0, state.lockState.remainingSeconds - 1);
      const rem = state.lockState.remainingSeconds;
      document.getElementById("ringTime").textContent = fmtDur(rem);
    }
  }, 1000);

  render();
  if (isWebView2) send("getState");
})();
