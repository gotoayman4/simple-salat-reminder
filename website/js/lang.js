/* Bilingual EN/AR content for the landing page.
 * Applies translations to every [data-i18n] element and flips <html lang/dir>.
 * Language persists in localStorage; defaults to the browser language. */
(function () {
  "use strict";

  var STORAGE_KEY = "ssr-lang";

  var I18N = {
    en: {
      title: "Simple Salat Reminder — Prayer times, Adhan & Iqamah reminders for Windows",
      brand: "Simple Salat Reminder",
      navFeatures: "Features",
      navStages: "How reminders work",
      navPrivacy: "Privacy",
      navFaq: "FAQ",
      navDownload: "Download",
      heroChipFree: "Free & open source",
      heroChipNoAdmin: "No admin rights needed",
      heroChipPrivate: "No tracking, no ads",
      heroTitle: "Prayer times, Adhan & Iqamah reminders — quietly in your system tray",
      heroSubtitle: "A lightweight Windows app that reminds you of every prayer in four stages — before Adhan, at Adhan, before Iqamah and at Iqamah — with a tray badge and a small floating pill showing the countdown.",
      heroDownload: "Download for Windows",
      heroViewSource: "Source on GitHub",
      verLabel: "Version",
      heroVersionNote: " · Windows 10/11 (64-bit) · .NET runtime included · per-user install, no admin rights",
      mockPrayer: "Asr",
      mockTime: "4:32 PM",
      mockCountdown: "Iqamah in 20m",
      featuresTitle: "Why Simple Salat Reminder?",
      featuresSubtitle: "Precise Adhan and Iqamah reminders with nothing you don't need.",
      f1t: "Four-stage reminders",
      f1d: "Pre-Adhan, Adhan, Pre-Iqamah and Iqamah alerts with a custom offset for every prayer (0–90 minutes).",
      f2t: "Floating pill & tray badge",
      f2d: "An always-on-top mini pill shows the next prayer and countdown; the tray badge shows minutes remaining — font, colors, opacity and position all customizable.",
      f3t: "Bilingual interface",
      f3d: "Complete English and Arabic (right-to-left) interfaces, with Turkish and Kurdish supported in app data.",
      f4t: "Multiple prayer-time sources",
      f4d: "Offline astronomical calculation plus Al-Adhan, SalahHour, QCH and WaktuSolat — cached so times work without internet.",
      f5t: "One-click location setup",
      f5d: "Automatic detection or country/city search, with coordinates and a suggested calculation method resolved when you save.",
      f6t: "Adhan audio & toasts",
      f6d: "Bundled adhan recitations, your own sound files, and Windows toast notifications at exactly the right moment.",
      stagesTitle: "How the reminder engine works",
      stagesSubtitle: "Four stages for every prayer, tuned per prayer.",
      stage1t: "Pre-Adhan",
      stage1d: "A customizable heads-up minutes before the Adhan.",
      stage2t: "Adhan",
      stage2d: "Alert and adhan audio when the time enters.",
      stage3t: "Pre-Iqamah",
      stage3d: "A colored countdown as Iqamah approaches.",
      stage4t: "Iqamah",
      stage4d: "A final alert at your configured Iqamah time.",
      privacyTitle: "Your data stays on your device",
      privacyBody: "All settings, caches and logs are stored locally in your own user profile. No accounts, no cloud, no telemetry, no ads.",
      faqTitle: "Frequently asked questions",
      q1: "Does installing require administrator rights?",
      a1: "No. The installer and every future update install per-user with no admin prompt — uninstalling doesn't need admin either.",
      q2: "Which Windows versions are supported?",
      a2: "Windows 10 and Windows 11 (64-bit). The .NET runtime is bundled inside the installer — nothing to install first.",
      q3: "Is it free?",
      a3: "Yes — MIT licensed and fully open source on GitHub.",
      q4: "How do updates work?",
      a4: "The app quietly checks GitHub for new releases and asks before downloading. Updates install when you quit the app — never forced, never interrupting you.",
      ctaTitle: "Ready to try it?",
      ctaBody: "Grab the latest version — the download button always serves the newest release.",
      ctaDownload: "Download the latest version",
      footerLine: "MIT License · Source on GitHub",
      footerPrivacy: "Fully private — everything stays local."
    },
    ar: {
      title: "منبّه الصلاة البسيط — مواقيت الصلاة والأذان وتنبيهات الإقامة لنظام ويندوز",
      brand: "منبّه الصلاة البسيط",
      navFeatures: "الميزات",
      navStages: "مراحل التنبيه",
      navPrivacy: "الخصوصية",
      navFaq: "الأسئلة الشائعة",
      navDownload: "التحميل",
      heroChipFree: "مجاني ومفتوح المصدر",
      heroChipNoAdmin: "لا يحتاج صلاحيات المسؤول",
      heroChipPrivate: "بدون تتبع أو إعلانات",
      heroTitle: "مواقيت الصلاة والأذان وتنبيهات الإقامة — بهدوء في شريط النظام",
      heroSubtitle: "تطبيق ويندوز خفيف يذكّرك بكل صلاة على أربع مراحل — قبل الأذان، وعند الأذان، وقبل الإقامة، وعند الإقامة — مع شارة في شريط المهام وشريط عائم صغير يعرض العدّ التنازلي.",
      heroDownload: "التحميل لنظام ويندوز",
      heroViewSource: "المصدر على GitHub",
      verLabel: "الإصدار",
      heroVersionNote: " · ويندوز 10/11 (64-بت) · وقت تشغيل ‎.NET مدمج · تثبيت لكل مستخدم دون صلاحيات المسؤول",
      mockPrayer: "العصر",
      mockTime: "4:32 م",
      mockCountdown: "الإقامة بعد 20 د",
      featuresTitle: "لماذا منبّه الصلاة البسيط؟",
      featuresSubtitle: "تنبيهات دقيقة للأذان والإقامة، بلا أي تعقيد إضافي.",
      f1t: "تنبيهات على أربع مراحل",
      f1d: "تنبيهات قبل الأذان وعند الأذان وقبل الإقامة وعند الإقامة، مع مدة مخصّصة لكل صلاة من 0 إلى 90 دقيقة.",
      f2t: "شريط عائم وشارة في شريط المهام",
      f2d: "شريط صغير دائم الظهور يعرض الصلاة القادمة والعدّ التنازلي، وشارة في شريط المهام تعرض الدقائق المتبقية — مع تخصيص كامل للخط والألوان والشفافية والموضع.",
      f3t: "واجهة ثنائية اللغة",
      f3d: "واجهة كاملة بالعربية (من اليمين إلى اليسار) والإنجليزية، مع دعم التركية والكردية في بيانات التطبيق.",
      f4t: "مصادر متعددة للمواقيت",
      f4d: "حساب فلكي يعمل دون اتصال، بالإضافة إلى Al-Adhan وSalahHour وQCH وWaktuSolat — مع تخزين محلي يجعل المواقيت تعمل دون إنترنت.",
      f5t: "تحديد الموقع بنقرة واحدة",
      f5d: "كشف تلقائي للموقع أو بحث عن الدولة والمدينة، مع إيجاد الإحداثيات وطريقة الحساب المقترحة تلقائيًا عند الحفظ.",
      f6t: "صوت الأذان والتنبيهات",
      f6d: "تلاوات أذان مدمجة، وإمكانية استخدام ملفات صوتك الخاصة، وإشعارات ويندوز المنبثقة في الوقت المناسب تمامًا.",
      stagesTitle: "كيف يعمل محرك التنبيهات؟",
      stagesSubtitle: "أربع مراحل لكل صلاة، مضبوطة لكل صلاة على حدة.",
      stage1t: "قبل الأذان",
      stage1d: "تنبيه مسبق قابل للتخصيص قبل الأذان بدقائق محددة.",
      stage2t: "الأذان",
      stage2d: "تنبيه وصوت أذان عند دخول الوقت.",
      stage3t: "قبل الإقامة",
      stage3d: "عدّ تنازلي ملوّن كلما اقترب وقت الإقامة.",
      stage4t: "الإقامة",
      stage4d: "تنبيه أخير عند وقت الإقامة الذي حدّدته.",
      privacyTitle: "بياناتك تبقى على جهازك",
      privacyBody: "جميع الإعدادات والملفات المؤقتة والسجلات تُحفظ محليًا في ملف تعريف المستخدم الخاص بك. لا حسابات، ولا سحابة، ولا تتبع، ولا إعلانات.",
      faqTitle: "الأسئلة الشائعة",
      q1: "هل يحتاج التثبيت صلاحيات المسؤول؟",
      a1: "لا. يعمل المثبّت وكل تحديث لاحق على مستوى مستخدمك دون أي طلب صلاحيات، وإلغاء التثبيت لا يحتاج صلاحيات أيضًا.",
      q2: "ما إصدارات ويندوز المدعومة؟",
      a2: "ويندوز 10 وويندوز 11 (64-بت). وقت تشغيل ‎.NET مدمج داخل المثبّت — لا حاجة لتثبيت أي شيء مسبقًا.",
      q3: "هل التطبيق مجاني؟",
      a3: "نعم — مرخّص برخصة MIT ومفتوح المصدر بالكامل على GitHub.",
      q4: "كيف تعمل التحديثات؟",
      a4: "يتحقق التطبيق بهدوء من الإصدارات الجديدة على GitHub ويطلب موافقتك قبل التحميل، ثم يثبّت التحديث عند إغلاق التطبيق — دون إجبار وبدون مقاطعة عملك.",
      ctaTitle: "جاهز لتجربته؟",
      ctaBody: "حمّل الإصدار الأحدث — زر التحميل يخدم دائمًا أحدث إصدار.",
      ctaDownload: "تحميل أحدث إصدار",
      footerLine: "مرخّص برخصة MIT · المصدر على GitHub",
      footerPrivacy: "خصوصية كاملة — كل شيء يبقى محليًا."
    }
  };

  function applyLang(lang) {
    if (!I18N[lang]) lang = "en";
    document.documentElement.lang = lang;
    document.documentElement.dir = (lang === "ar") ? "rtl" : "ltr";
    var dict = I18N[lang];
    var nodes = document.querySelectorAll("[data-i18n]");
    for (var i = 0; i < nodes.length; i++) {
      var key = nodes[i].getAttribute("data-i18n");
      if (dict[key] !== undefined) nodes[i].textContent = dict[key];
    }
    try { localStorage.setItem(STORAGE_KEY, lang); } catch (e) { /* private mode */ }
    document.getElementById("langToggle").textContent = (lang === "ar") ? "English" : "العربية";
  }

  function currentLang() {
    var stored = null;
    try { stored = localStorage.getItem(STORAGE_KEY); } catch (e) { /* private mode */ }
    if (stored === "ar" || stored === "en") return stored;
    return (navigator.language || "").toLowerCase().indexOf("ar") === 0 ? "ar" : "en";
  }

  document.addEventListener("DOMContentLoaded", function () {
    applyLang(currentLang());
    document.getElementById("langToggle").addEventListener("click", function () {
      var next = (document.documentElement.lang === "ar") ? "en" : "ar";
      applyLang(next);
    });
  });
})();
