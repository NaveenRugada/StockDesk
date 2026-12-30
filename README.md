# StockDesk

A small Windows desktop app for tracking stock and creating invoices, built with WPF and .NET 10.

![Dashboard](docs/dashboard.png)

## What it does

- Keeps a product list with search, stock counts and reorder alerts
- Stores customers
- Creates invoices, checks stock and deducts it when the invoice is saved
- Exports invoices to PDF ([sample](docs/sample-invoice.pdf))
- Shows currency and dates in the user's Windows regional format

| New invoice | Invoices |
| --- | --- |
| ![New invoice](docs/new-invoice.png) | ![Invoices](docs/invoices.png) |

## Run it

You need Windows and the .NET 10 SDK or later.

```powershell
dotnet run --project App
```

Run the tests:

```powershell
dotnet test
```

The first run adds demo data. The database is saved at `%LOCALAPPDATA%\StockDesk\stockdesk.db`; delete that file to start again, or set `STOCKDESK_DB` to use another file. Edit `App/business.json` to change the seller details and default tax rate.

## How it's built

| Folder | Contents |
| --- | --- |
| `App/Models` | Products, customers and invoices |
| `App/Data` | EF Core context for SQLite, and demo data |
| `App/Services` | Business rules, PDF export and dialogs |
| `App/ViewModels` | Screen logic, using CommunityToolkit.Mvvm |
| `App/Views`, `App/Themes` | XAML screens and styles |
| `Tests` | xUnit tests that run against in-memory SQLite |

Some choices worth knowing about:

- **An invoice and its stock change are saved in one transaction.** If any item is short, nothing is saved.
- **Invoices keep their own copy of product names and prices,** so later price changes don't alter old invoices.
- **View models never open windows directly.** They use `IDialogService`, which keeps them testable.
- **Number fields are validated as text,** so a typing mistake shows an error and never saves an older value.
- **PDFsharp stays at 6.2.4,** the MIT-licensed release. Versions 6.5 and later are AGPL.

## Limits

This is a single-user sample. It has no login, and it creates its database directly; a production version would use EF Core migrations to upgrade existing data.
