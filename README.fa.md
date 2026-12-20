<div dir="rtl" align="right">

<p align="center">
  <img src="docs/banner.svg" alt="speedthree — مانیتورینگ زنده شبکه، فایروال WFP و مدیریت DNS ویندوز" width="100%" />
</p>

<p align="center">

[![CI](https://github.com/0003-team/speed3/actions/workflows/ci.yml/badge.svg)](https://github.com/0003-team/speed3/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/0003-team/speed3?style=flat-square&color=10B981&label=Download)](https://github.com/0003-team/speed3/releases/latest)
[![Platform](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6?style=flat-square)](https://github.com/0003-team/speed3/releases/latest)
[![License: BSD-3-Clause](https://img.shields.io/badge/License-BSD--3--Clause-38BDF8?style=flat-square)](LICENSE)
[![Support](https://img.shields.io/badge/Support-Donate-F43F5E?style=flat-square&logo=heart&logoColor=white)](https://daramet.com/aliziaee1382)

</p>

# speedthree — ابزار بومی و سبک مدیریت شبکه ویندوز

**مانیتورینگ زنده دانلود/آپلود، ثبت تاریخچه مصرف هر برنامه، فایروال سطح کرنل (WFP) و تغییر/تست سرعت DNS — ساخته‌شده با `.NET Framework 4.8` بدون هیچ وابستگی خارجی.**

🇬🇧 [English](README.md) · 🇮🇷 فارسی

---

## پیش‌نمایش محیط برنامه

<p align="center">
  <img src="docs/screenshots/en/dashboard-dark.png" alt="داشبورد زنده شبکه speedthree" width="100%" />
</p>

<table>
  <tr>
    <td width="50%"><img src="docs/screenshots/en/history.png" alt="تاریخچه مصرف اینترنت برنامه‌ها" width="100%" /></td>
    <td width="50%"><img src="docs/screenshots/en/dns.png" alt="مدیریت و تست سرعت DNS" width="100%" /></td>
  </tr>
  <tr>
    <td colspan="2" align="center"><img src="docs/screenshots/en/firewall.png" alt="فایروال اختصاصی برنامه‌ها WFP" width="82%" /></td>
  </tr>
</table>

---

## دانلود نسخه آماده ویندوز (بدون نیاز به برنامه‌نویسی)

آخرین نسخه آماده را مستقیم از بخش **[Releases گیت‌هاب](https://github.com/0003-team/speed3/releases/latest)** دانلود کنید:

| نوع نسخه | فایل دانلودی | توضیح |
| :--- | :--- | :--- |
| **نصاب ویندوز** | `speedthree-Setup.exe` | میانبر منوی استارت، گزینه آیکون دسکتاپ، اجرای خودکار بی‌صدا و حذف تمیز |
| **نسخه پرتابل** | `speedthree-portable.zip` / `speedthree.exe` | اجرای مستقیم بدون نیاز به نصب |
| **بررسی سلامت فایل** | `SHA256SUMS.txt` | کدهای SHA256 برای اطمینان از سالم بودن فایل |

> **هشدار SmartScreen / آنتی‌ویروس:** به دلیل نداشتن امضای دیجیتال تجاری و تعامل مستقیم با APIهای سطح پایین شبکه، فایروال WFP و DNS، ممکن است ویندوز یا برخی آنتی‌ویروس‌ها هشدار کاذب (False Positive) نشان دهند. می‌توانید فایل را با `SHA256SUMS.txt` بررسی کنید یا مستقیم از سورس با `build.bat` بسازید.

---

## امکانات اصلی

* **داشبورد زنده شبکه:** نمایش لحظه‌ای سرعت دانلود/آپلود با نمودار دوخطی، اوج سرعت، تعداد سوکت‌های TCP/UDP، مصرف CPU/RAM و لیست برنامه‌های فعال همراه با جستجو و منوی راست‌کلیک.
* **ویجت شناور روی تسک‌بار:** نوار کوچک و همیشه در دسترس کنار تسک‌بار برای دیدن سرعت لحظه‌ای.
* **تاریخچه آفلاین مصرف:** ثبت خودکار مصرف اینترنت به تفکیک برنامه (۲۴ ساعت / ۷ روز / ۳۰ روز / کل)، گزارش تک‌برنامه، مقایسه چند برنامه، بازه زمانی دلخواه و خروجی CSV.
* **فایروال اختصاصی برنامه‌ها (WFP):** مسدودسازی یا رفع انسداد اینترنت هر فایل `.exe` در سطح کرنل ویندوز (نیازمند دسترسی ادمین).
* **مدیریت و تست سرعت DNS:** تغییر سریع DNS (شکن، رادار گیم، ۴۰۳، الکترو، بگذر، کلودفلر، گوگل، کوآد۹ و سفارشی)، بنچمارک هم‌زمان، تست دامنه و پاک‌سازی کش DNS.
* **بررسی آی‌پی عمومی (My IP):** نمایش IP عمومی، موقعیت جغرافیایی، ISP/ASN و وضعیت اتصال روی HTTPS.
* **بررسی خودکار آپدیت + دوزبانه:** چک کردن خودکار ریلیز جدید از `0003-team/speed3`، پشتیبانی فارسی/انگلیسی و تم تاریک/روشن.

---

## بیلد از سورس

بدون نیاز به Visual Studio یا پکیج NuGet، فقط فایل `build.bat` را اجرا کنید:

<div dir="ltr" align="left">

```bat
build.bat
```

</div>

---

## حمایت و دونیت

<p align="center">
  <a href="https://daramet.com/aliziaee1382" target="_blank" rel="noopener noreferrer">
    <img src="docs/donate-banner.jpg" alt="حمایت از تیم 0003" width="100%" />
  </a>
</p>

## لینک‌ها

<div align="center" dir="ltr">

[![Website](https://img.shields.io/badge/Website-speed.ali0003.ir-38BDF8?style=for-the-badge&logo=googlechrome&logoColor=white)](https://speed.ali0003.ir)
[![Telegram](https://img.shields.io/badge/Telegram-zerozerozerotreebot-26A5E4?style=for-the-badge&logo=telegram&logoColor=white)](https://t.me/zerozerozerotreebot)
[![Instagram](https://img.shields.io/badge/Instagram-te0003am-E4405F?style=for-the-badge&logo=instagram&logoColor=white)](https://instagram.com/te0003am)
[![Support](https://img.shields.io/badge/Support-Daramet-F43F5E?style=for-the-badge&logo=heart&logoColor=white)](https://daramet.com/aliziaee1382)

</div>

---

## لایسنس

این پروژه تحت لایسنس **BSD-3-Clause** منتشر می‌شود — فایل [LICENSE](LICENSE) را ببینید. حفظ نام و اعلان حق نشر سازنده اصلی (`0003`) الزامی است.

</div>
