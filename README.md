# Trading Company

Навчальний проєкт торговельної компанії: SQL Server DAL, бізнес-логіка, консоль, WPF та ASP.NET Core MVC.

## Третя частина — MVC

```powershell
dotnet run --project TradingCompany.Mvc --launch-profile http
```

Відкрити **http://localhost:5247**.

| Обліковий запис | Пароль | Доступ |
|---|---|---|
| `manager1` (також manager2 … manager25) | `Manager123!` | Залишки, пошук і власні замовлення |
| `viewer` | `Viewer123!` | Каталог і профіль; замовлення закриті |

Демонстраційні акаунти створюються в Development. Якщо пароль менеджера вже було змінено, використовуйте чинний пароль. Через реєстрацію можна створити власний акаунт без прав завідувача.

Докладно: [інструкція MVC і відповідність вимогам IW3](docs/MVC_PART3_UA.md).

## Друга частина — WPF

```powershell
dotnet run --project TradingCompany.WPF
```

[Інструкція WPF](docs/WPF_PART2_UA.md).

## Перевірка

```powershell
dotnet build TradingCompany.DAL.sln -c Release
dotnet test TradingCompany.DAL.sln -c Release
```

Для локального запуску потрібні Windows, .NET 8 SDK/Runtime (для WPF — Desktop Runtime) та SQL Server LocalDB. База створюється автоматично; дані наявної бази зберігаються. Інший SQL Server задається змінною `TRADING_COMPANY_SQLSERVER` або User Secrets вебпроєкту.
