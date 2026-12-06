# ITI_OnlineStore

تطبيق متجر إلكتروني مبني بـ ASP.NET Core MVC وEntity Framework Core وSQL Server. يدعم تصفح المنتجات والأقسام والبحث والترتيب، الحسابات، سلة المشتريات والطلبات، البائعين، لوحة الإدارة، المفضلة والتقييمات، ومساعدًا اختياريًا.

## المتطلبات

- .NET 10 SDK
- SQL Server LocalDB أو SQL Server Express/عادي

## تشغيل سريع في Visual Studio

1. افتح `ITI_OnlineStore.slnx`.
2. تأكد أن SQL Server LocalDB مثبت ويعمل. إذا تعذر تشغيله، استخدم SQL Server آخر واضبط الاتصال عبر User Secrets.
3. اجعل `ITI_OnlineStore` مشروع التشغيل وشغّله بملف تعريف HTTPS.

في Development يطبق التطبيق migrations تلقائيًا، ويحدّث بيانات الكتالوج التجريبي لتطابق الصور الموجودة. السلوك مضبوط في `appsettings.Development.json` فقط. لا تُطبّق migrations تلقائيًا في الإنتاج.

لإنشاء مسؤول أول مرة في Development، اضبط البريد وكلمة المرور في User Secrets قبل تشغيل التطبيق. يمكن تمرير المتغيرين نفسيهما في بيئة النشر عند أول تشغيل:

```powershell
cd ITI_OnlineStore
dotnet user-secrets set "BootstrapAdmin:Email" "admin@example.com"
dotnet user-secrets set "BootstrapAdmin:Password" "<a strong password>"
```

ستظهر وصلة **Admin dashboard** بعد تسجيل الدخول بحساب المسؤول. حسابات التسجيل الجديدة تبدأ كعملاء، وتحتاج موافقة الإدارة لتصبح بائعًا.

## التشغيل من الطرفية

من جذر المستودع:

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=(localdb)\MSSQLLocalDB;Database=FinalProjectDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
dotnet run --project ITI_OnlineStore/ITI_OnlineStore.csproj
```

لتخزين اتصال خاص أو مفتاح المساعد محليًا:

```powershell
cd ITI_OnlineStore
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<connection string>"
dotnet user-secrets set "Anthropic:ApiKey" "<api key>"
```

مفتاح Anthropic اختياري؛ يعمل المساعد بإجابة محلية بدونه. في الإنتاج استخدم متغيرات البيئة `ConnectionStrings__DefaultConnection` و`Anthropic__ApiKey`، وشغّل migrations كخطوة نشر منفصلة. لا تحفظ كلمات مرور أو مفاتيح أو نسخ قواعد البيانات في المستودع.

## التحقق الآلي

GitHub Actions يبني المشروع عند كل push أو pull request إلى `main`.
