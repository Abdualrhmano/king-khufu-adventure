# تجربة Unity على GitHub Actions قبل تثبيت Hub

يوجد في جذر المستودع workflow باسم `.github/workflows/unity-webgl.yml`. هو **يدوي** من تبويب Actions عبر `workflow_dispatch`، ويعمل أيضًا عند دفع تغييرات تلمس `unity/**`. يبني WebGL من `unity/KingKhufuUnity` ويرفع الناتج كـartifact باسم `KingKhufuWebGL` فقط.

## مهم جدًا

- لا ينشر هذا الـworkflow على GitHub Pages.
- لا يستبدل `index.html` الحالي ولا يغيّر رابط اللعب الحالي.
- التفعيل مطلوب مرة واحدة من صاحب حساب Unity/GitHub: إضافة الأسرار في GitHub فقط من **Settings → Secrets and variables → Actions → New repository secret**.
- الأسرار المطلوبة هي `UNITY_LICENSE` و`UNITY_EMAIL` و`UNITY_PASSWORD`.
- لا تُرسل هذه القيم في الشات ولا تُكتب في الكود أو README أو أي ملف داخل المستودع.
- أول تشغيل بلا الأسرار سيفشل عند خطوة ترخيص Unity؛ هذا متوقع ولا يعني أن كود اللعبة مكسور.

## الحصول على UNITY_LICENSE

اتبع وثائق GameCI الرسمية لطلب ملف تفعيل Unity الشخصي/المجاني ثم تحويله إلى محتوى ترخيص، وضع الناتج كاملًا في سر `UNITY_LICENSE`. البريد وكلمة المرور هما بيانات حساب Unity نفسه ويوضعان فقط في `UNITY_EMAIL` و`UNITY_PASSWORD`.

## التشغيل

1. ادفع مجلد `unity/` وملف `.github/workflows/unity-webgl.yml` إلى GitHub.
2. أضف الأسرار الثلاثة في GitHub Secrets.
3. افتح **Actions → Unity WebGL (King Khufu) → Run workflow**.
4. عند نجاح البناء نزّل artifact باسم `KingKhufuWebGL` من صفحة التشغيل.
5. لتشغيل WebGL محليًا قدّم مجلد البناء بخادم HTTP محلي بسيط؛ فتح `index.html` مباشرة من القرص قد يمنعه المتصفح.

إذا فشل البناء، اقرأ أول خطأ حقيقي في سجل خطوة **Build Unity WebGL**؛ أخطاء الترخيص تظهر قبل تجميع الكود، وأخطاء C# تظهر بأسماء الملفات والأسطر.
