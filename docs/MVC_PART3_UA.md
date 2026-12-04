# IW3. ASP.NET Core MVC — Trading Company

## Запуск

У Visual Studio відкрийте `TradingCompany.DAL.sln`, призначте `TradingCompany.Mvc` початковим проєктом і запустіть профіль `http` (Ctrl+F5).

Або з кореня репозиторію:

```powershell
dotnet run --project TradingCompany.Mvc --launch-profile http
```

Адреса: **http://localhost:5247**. WPF і консоль залишаються окремими програмами.
.NET 8 вибрано для сумісності з чинним рішенням і встановленим SDK 9; використано методи ASP.NET Core з методичок, без вимоги встановлювати SDK 10.

Стандартний SQL Server — `(localdb)\MSSQLLocalDB`, база `TradingCompanyDalDemo`. Рядок підключення читається зі змінної `TRADING_COMPANY_SQLSERVER`, далі `ConnectionStrings:TradingCompany` (User Secrets/конфігурація), потім зі стандартного локального значення. При першому запуску створюються таблиці й початкові дані; початкові записи не перезаписуються.

```powershell
dotnet user-secrets set --project TradingCompany.Mvc "ConnectionStrings:TradingCompany" "Server=(localdb)\MSSQLLocalDB;Database=TradingCompanyDalDemo;Integrated Security=True;TrustServerCertificate=True;"
```

## Облікові записи та доступ

У Development (`DemoAccounts:Enabled=true`):

- `manager1 / Manager123!` — завідувач складу. Також підтримуються manager2 … manager25. Наявні справжні хеші паролів зберігаються, тому змінений раніше пароль залишається чинним.
- `viewer / Viewer123!` — користувач без ролі завідувача. Це демонструє пункт 3.a з фото: вхід дозволений, привілейовані функції — закриті.
- Реєстрація створює лише `Viewer`. Роль та ідентифікатор менеджера не приймаються з форми.

Після входу менеджера меню містить «Залишки» та «Замовлення». Для Viewer доступні каталог, профіль і зміна пароля; пряме відкриття `/Orders`, `/Orders/Create` або `/Inventory` веде на «Доступ заборонено». Анонімний користувач перенаправляється на вхід. Стороннє замовлення повертає 404.

Паролі зберігаються через PBKDF2-SHA256 із випадковою сіллю. Зміна пароля менеджера оновлює вебакаунт і пароль WPF в одній SQL-транзакції. Нова security stamp робить попередні вебсесії недійсними; після зміни потрібен повторний вхід. Паролі, cookie й дані форм не записуються в журнал.

## Робота менеджера

1. «Залишки»: GET-пошук за назвою/артикулом/постачальником, сортування та напрямок сортування.
2. «Замовлення»: власні записи, фільтр активних і GET-пошук за номером, постачальником або примітками.
3. «Нове замовлення»: обрати постачальника; товари завантажуються зі службової MVC-дії `Products`. Додати рядки, вказати кількість, дату й примітки. Сума перераховується у браузері, але сервер сам визначає ціни та права.
4. «Зберегти замовлення з товарами»: BL перевіряє всі позиції, а DAL зберігає весь документ транзакцією. Після POST діє PRG — перенаправлення на деталі й одноразове повідомлення `TempData`.
5. «Редагувати»: сервер заново читає запис за ID маршруту, перевіряє власника й переносить лише дозволені поля. Постачальник, менеджер, початкова дата й ціни не беруться з HTTP-форми. Позиції можна змінювати лише в Draft.
6. «Змінити статус»: окрема форма; допустимі переходи перевіряє наявний `OrderWorkflowService`.
7. «Видалити»: GET показує підтвердження; видалення виконується лише POST із CSRF-токеном. Видаляється лише власна чернетка.

Якщо JavaScript вимкнено, на створенні є GET-вибір постачальника «Показати товари», а поля й бізнес-правила перевіряє сервер. Форми після помилки повертаються без перенаправлення і зберігають введені значення.

## Відповідність вимогам фото

| Вимога IW3 | Реалізація |
|---|---|
| ASP.NET Core MVC | `TradingCompany.Mvc`, контролери, Razor Views, маршрутизація |
| Функції обраної ролі | `InventoryController`, повний CRUD і статуси в `OrdersController` |
| Класи бізнес-логіки | Спільні `IWarehouseService`, `IOrderWorkflowService`, `ManagerAccess`; `WebAccountService`, `CatalogService` у BL |
| Інверсія залежностей | Конструктори контролерів приймають інтерфейси; Scoped-реєстрації в Program |
| AutoMapper для DTO і моделей представлень | `DtoToViewModelProfile`, `IMapper` через DI, `context.Items` для назв постачальників; окремі моделі форм |
| Валідація | DataAnnotations, ModelState, IValidatableObject, власний DeliveryDateAttribute з IClientModelValidator, Remote-перевірка логіна, unobtrusive validation, повторні правила BL |
| Автентифікація | Cookie, ClaimsPrincipal, AccountController, вхід/реєстрація/вихід/профіль/зміна пароля |
| Авторизація та користувач без привілеїв | Authorize(Roles=WarehouseManager) на класах контролерів, AllowAnonymous для публічних сторінок, Viewer-акаунт |
| Тести контролерів | `TradingCompany.Mvc.Tests/ControllerTests.cs`: NUnit, Moq, ViewResult/Redirect/NotFound/ModelState/TempData |

## Як застосовані три методички

**08-mvc-part2-binding-crud.md:** GET/POST, Tag Helpers, окремі моделі показу й форми, AutoMapper Profile і словник у context.Items, колекції `Lines[i]`, BindNever/ValidateNever, PRG/TempData, GET-підтвердження та POST-видалення, 404, серверна і клієнтська валідація, власний атрибут з TimeProvider і віддалена перевірка логіна.

AutoMapper — **16.3.0**: це виправлена версія тієї самої гілки 16.x, з тим самим API, що 16.2.0 у методичці. NuGet виявив у 16.2.0 відомі помилки рекурсії; [опис виправлення](https://github.com/advisories/GHSA-6vhm-j9h7-f9gh). Як зазначено у методичці, без ключа AutoMapper показує повідомлення про ліцензію; режим розробки й тестування підтримується. Ключ, якщо потрібен для іншого способу використання, не слід зберігати в Git.

**09-mvc-part3-auth (1).md:** власна cookie-автентифікація, як в основному MVC-проєкті методички; спільний інтерфейс тільки для читання `ICurrentUser`, WPF UserSession — Singleton, веб CookieUserSession — Scoped. `UseAuthentication` перед `UseAuthorization`, безпечний returnUrl через IsLocalUrl, захист GET і POST на рівні класу контролера. ASP.NET Core Identity у методичці є окремою демонстрацією альтернативного підходу; основна програма, як і приклад викладача, використовує власні таблиці й cookie.

**10-mvc-part4-logging-errors-localization-tests.md:** ILogger із шаблонами та областю OrderId, рівні Information/Debug, RequestTimingMiddleware з тривалістю запиту, глобальний LogInvalidModelStateFilter (тільки назви полів), UseExceptionHandler, UseStatusCodePagesWithReExecute, сторінки 404/403/500 з ID запиту, Resources .resx, uk-UA/en-US, IViewLocalizer та IStringLocalizer, локалізація DataAnnotations і перемикач мови з cookie. Контролери, фільтр, middleware, моделі та реальні HTTP-запити тестуються окремо.

## Тести

```powershell
dotnet test TradingCompany.Mvc.Tests -c Release
dotnet test TradingCompany.DAL.sln -c Release
```

Модульні тести: AutoMapper configuration, вибір правильного представлення, ModelState і повторне заповнення списків, виклики BL, помилки BL, PRG, safe returnUrl, реєстрація, вихід, логування без значень паролів, middleware й власна валідація.

Інтеграційні тести: WebApplicationFactory та справжня окрема тимчасова LocalDB; HTML-форми зі справжніми antiforgery-токенами, розділення cookie різних клієнтів, відмова для Viewer, підробка ролі/власника/постачальника, повний CRUD, числові помилки model binding, статуси, зміна пароля та відкликання старих cookie, культура з cookie, 400 без токена, 404 і безпечна 500. Після тестів їхні бази видаляються; робочі замовлення не змінюються.

## Коротко про прив'язку моделі

MVC читає дані форми, маршруту й query string один раз на HTTP-запит. Неправильне число не зберігається: помилка додається до ModelState, контролер повертає ту саму форму. Числа й дати форматуються культурою запиту; поля типу date передають стандартне HTML-значення, кількість — ціле число. DTO не приймається як параметр POST, щоб клієнт не міг призначити ManagerId, статус або ціну. Клієнтська валідація допомагає користувачу, але сервер і BL перевіряють усе повторно.

## Публікація для локального запуску

```powershell
dotnet publish TradingCompany.Mvc -c Release -o artifacts/mvc-publish
```

У Development використовуються навчальні акаунти. У Production навчальне створення акаунтів вимкнено; потрібні конфігурація SQL Server і HTTPS. Для зовнішнього розміщення також потрібно налаштувати сервер та постійне сховище Data Protection keys — поточна інструкція стосується локальної здачі роботи.
