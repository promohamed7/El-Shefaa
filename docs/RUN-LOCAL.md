# تشغيل وصلة على جهازك (من غير استضافة)

المشروع كله بيشتغل على جهازك: قاعدة البيانات، والـ API، والموقع. مفيش أي حاجة بتتدفع.

## الطريقة الأسهل: Docker (أمر واحد)

**المطلوب:** [Docker Desktop](https://www.docker.com/products/docker-desktop/) (ويندوز أو ماك أو لينكس) شغال.

1. من فولدر المشروع:
   ```bash
   docker compose up -d --build
   ```
   أول مرة بتاخد كام دقيقة (بيحمّل SQL Server و.NET وNode ويبني المشروع). بعد كده بتبقى ثواني.
2. افتح **http://localhost:8080**
3. ادخل كأدمن: `admin@wasla.local` / `Admin#12345`

**الإيميلات:** مفيش إيميل حقيقي بيتبعت محليًا. رابط تأكيد الحساب بيتكتب في سجل الـ API:

```bash
docker compose logs api | grep "Email to"
```

انسخ الرابط من السطر وافتحه في المتصفح.

### أوامر مفيدة

| عايز | الأمر |
| --- | --- |
| توقف المشروع (البيانات بتفضل) | `docker compose stop` |
| تشغّله تاني | `docker compose start` |
| تشوف سجل الـ API | `docker compose logs -f api` |
| تبني من جديد بعد `git pull` | `docker compose up -d --build` |
| تمسح كل البيانات وتبدأ من الأول | `docker compose down -v` |

- Swagger: http://localhost:8080/swagger
- Hangfire (المهام الخلفية): http://localhost:8080/hangfire

### الإعدادات (اختياري)

انسخ `.env.example` باسم `.env` وغيّر اللي محتاجه: باسورد الأدمن، أو البورت لو 8080 مستخدم،
أو `TRIAGE_API_KEY` لو عايز الفرز يشتغل بـ Claude (من غيره بيشتغل بقواعد الكلمات).
بعد أي تغيير: `docker compose up -d`.

> **ماك بشريحة M1/M2/M3:** SQL Server معمول لمعالجات Intel. فعّل في Docker Desktop
> "Use Rosetta for x86/amd64 emulation" من Settings → General.

## من غير Docker (للتطوير على ويندوز)

**المطلوب:** .NET 10 SDK، وNode.js 22، وSQL Server LocalDB (بييجي مع Visual Studio).

1. مرة واحدة، الأسرار:
   ```powershell
   dotnet user-secrets set "Jwt:Key" "local-only-signing-key-change-me-0123456789abcdef" --project src/Shefaa.API
   dotnet user-secrets set "Seed:AdminEmail" "admin@wasla.local" --project src/Shefaa.API
   dotnet user-secrets set "Seed:AdminPassword" "Admin#12345" --project src/Shefaa.API
   ```
2. شغّل الـ API (بيعمل قاعدة البيانات لوحده أول مرة):
   ```powershell
   dotnet run --project src/Shefaa.API --urls http://localhost:5000
   ```
3. في ترمينال تاني، شغّل الموقع:
   ```powershell
   cd web
   npm install
   npm run dev
   ```
4. افتح **http://localhost:5173**. أي تعديل في الكود بيظهر على طول.

## ملاحظات

- قراءة صور الروشتة (OCR) اختيارية ومش شغالة في نسخة Docker. باقي الموقع كله شغال من غيرها.
- الرفع على Azure في الـ CI بقى يدوي (Actions → CI → Run workflow)، فـ main مش هيفشل بسبب الاستضافة.
- اللي على نفس شبكة الواي فاي يقدر يفتح الموقع من موبايله على `http://<IP جهازك>:8080`، بس زرار
  "قريب مني" محتاج HTTPS على الموبايل. اختار المكان من الخريطة بدل منه.
