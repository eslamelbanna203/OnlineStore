# OnlineStore

تطبيق متجر إلكتروني مبني بـ ASP.NET Core MVC وEntity Framework Core وSQL Server. يدعم تصفح المنتجات والأقسام والبحث والترتيب، الحسابات، سلة المشتريات والطلبات، البائعين، لوحة الإدارة، المفضلة والتقييمات، ومساعدًا اختياريًا.

## المتطلبات

- .NET 10 SDK
- SQL Server LocalDB أو SQL Server Express/عادي

## تشغيل سريع في Visual Studio

1. افتح `OnlineStore.slnx`.
2. تأكد أن SQL Server LocalDB مثبت ويعمل. إذا تعذر تشغيله، استخدم SQL Server آخر واضبط الاتصال عبر User Secrets.
3. اجعل `OnlineStore` مشروع التشغيل وشغّله بملف تعريف HTTPS.

في Development يطبق التطبيق migrations تلقائيًا ويضيف أربعة أقسام وستة منتجات تجريبية عند عدم وجود منتجات. السلوك مضبوط في `appsettings.Development.json` فقط. لا تُطبّق migrations تلقائيًا في الإنتاج.

## التشغيل من الطرفية

من جذر المستودع:

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=(localdb)\MSSQLLocalDB;Database=FinalProjectDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
dotnet run --project OnlineStore/OnlineStore.csproj
```

لتخزين اتصال خاص أو مفتاح المساعد محليًا:

```powershell
cd OnlineStore
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<connection string>"
dotnet user-secrets set "Anthropic:ApiKey" "<api key>"
```

مفتاح Anthropic اختياري؛ يعمل المساعد بإجابة محلية بدونه. في الإنتاج استخدم متغيرات البيئة `ConnectionStrings__DefaultConnection` و`Anthropic__ApiKey`، وشغّل migrations كخطوة نشر منفصلة. لا تحفظ كلمات مرور أو مفاتيح أو نسخ قواعد البيانات في المستودع.

## التحقق الآلي

GitHub Actions يبني المشروع عند كل push أو pull request إلى `main`.
