# androidos_x

لوحة تحكم خفيفة وسريعة لتشغيل وإدارة محاكي أندرويد (Android Emulator) على نظام Windows بضغطة واحدة، مبنية بتقنية **C# WPF** كملف تنفيذي واحد (`~118 KB`) يفتح في أقل من ثانية.

## المميزات
- تشغيل سريع (`Quick Boot`) وبارد (`Cold Boot`) مع اختيار `GPU` (`auto`, `host`, `swiftshader_indirect`).
- تكبير شاشة المحاكي تلقائياً وإخفاء إطار الهاتف (`-no-skin`) لتوافق أفضل مع جميع الشاشات.
- دعم وتشغيل اللغة العربية داخل المحاكي (`ar-EG`).
- تثبيت ملفات `APK` عبر السحب والإفلات أو اختيارها مباشرة باستخدام `ADB`.
- وضع التشغيل السريع عبر المعامل `--quick` أو تمرير مسار ملف `.apk` مباشرة.
- نافذة **معلومات التطبيق** وأيقونة تواصل مباشرة عبر **واتساب**: `+249906840981`.
- نظام تحديث متكامل وآمن عبر **GitHub Releases** وملف `update.json`:
  - التحقق الصارم من بنية `update.json` وبصمة `SHA-256`.
  - دعم التنزيل القابل للاستكمال (`.part` + HTTP `Range`).
  - مقارنة الإصدارات دلالياً (`SemVer` + `versionCode`) ودعم التحديث الإلزامي (`forceUpdate` / `minimumSupportedVersion`).
  - شاشة إدارة التحديثات بواجهتين (عربي / EN) وسجل آخر 10 إصدارات وذاكرة مؤقتة لمدة 30 دقيقة.

## هيكل المشروع
```text
├── src/
│   ├── Program.cs            # الواجهة الرئيسية ونافذة معلومات التطبيق ووضع --quick
│   ├── UpdateConfig.cs       # إعدادات الإصدار ومستودع GitHub
│   ├── UpdateModels.cs       # نماذج بيانات التحديث وحالة التنزيل
│   ├── UpdateService.cs      # الاتصال بـ GitHub API وتحليل update.json والتحقق الأمني
│   ├── UpdateDownloader.cs   # التنزيل القابل للاستكمال والتحقق من SHA-256 والاستبدال الآمن
│   ├── UpdateDialog.cs       # نافذة التحديث التفاعلية (7 حالات ديناميكية)
│   └── UpdateScreen.cs       # شاشة إدارة التحديثات (عربي / EN)
├── assets/
│   └── emulator-play.ico     # أيقونة التطبيق المدمجة
├── .github/workflows/
│   └── release-windows.yml   # أتمتة البناء ونشر GitHub Release و update.json
└── build.ps1                 # سكربت البناء المحلي باستخدام csc.exe
```

## البناء المحلي
يعمل على Windows باستخدام `csc.exe` المدمج في `.NET Framework 4.x` بدون أي حزم خارجية:

```powershell
.\build.ps1 -OutDir dist -GenerateManifest
```

يُنتج ملف `dist\androidos_x.exe` (حجم ~118 KB) وملف `dist\update.json` مع بصمة `SHA-256`.

## نشر إصدار جديد
1. حدّث `CurrentVersion` و`CurrentVersionCode` في `src/UpdateConfig.cs` و`AssemblyVersion` / `AssemblyFileVersion` في `src/Program.cs`.
2. ادفع التغييرات مع Tag بصيغة `vX.Y.Z`:
   ```bash
   git tag v1.0.1
   git push origin main --tags
   ```
3. سيقوم GitHub Actions ببناء `androidos_x.exe` وحساب `SHA-256` وتوليد `update.json` ونشرهما تلقائياً في صفحة الإصدارات.

## التشغيل
ضع ملف `androidos_x.exe` بجانب مجلدات المحاكي الأساسية:
- `emulator/`
- `platform-tools/`
- `system-images/`

## الدعم الفني
- واتساب: [+249906840981](https://wa.me/249906840981)
