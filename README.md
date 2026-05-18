# CampusCater (CENG 382 Lab)

Campus catering demo: ASP.NET Core Web API + MVC client, SQLite, JWT session auth, cart/checkout, PDF receipts, ratings, and location-based menu/caterer search.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download) (or the SDK version targeted by the projects)
- HTTPS dev certificates: `dotnet dev-certs https --trust`

## How to run the backend

```bash
cd CateringProject/Catering.WebApi
dotnet run
```

- HTTPS: **https://localhost:7136**
- HTTP: **http://localhost:5284**
- Swagger: **https://localhost:7136/swagger**

On startup the API applies migrations and runs `DbSeeder` (users, caterers, 11 menu items, sample data on first run; menu image URL sync on every start).

SQLite file: `Catering.WebApi/CateringDev.sqlite` (connection string in `appsettings.json`).

## How to run the frontend

Start the API first, then:

```bash
cd CateringProject/Catering.MvcClient
dotnet run
```

- HTTPS: **https://localhost:7132**
- HTTP: **http://localhost:5203**

`appsettings.json` → `WebApi:BaseAddress` must match the API URL (default `https://localhost:7136/`).

## Build the full solution

```bash
cd CateringProject
dotnet build CampusCater.slnx
```

Or build projects individually:

```bash
dotnet build Catering.WebApi/Catering.WebApi.csproj
dotnet build Catering.MvcClient/Catering.MvcClient.csproj
```

## Seed accounts (password for all: `Password123!`)

| Role    | Email                         | Display name   |
|---------|-------------------------------|----------------|
| Admin   | admin@catering.local          | System Admin   |
| Caterer | chef.ankara@catering.local    | Ayşe Yılmaz    |
| Caterer | events.istanbul@catering.local | Mehmet Kaya  |
| User    | elif.demir@example.com        | Elif Demir     |
| User    | can.ozturk@example.com        | Can Öztürk     |

## Demo flow (recommended)

### Customer (User)

1. Sign in as **elif.demir@example.com** / `Password123!`
2. **Menu** → optional: **Use My Location** → fill lat/lng → **Apply** (distance filter uses backend `/api/menu`)
3. Open a dish → **Details** → choose options → **Add to cart**
4. **Cart** → **Checkout** → submit simulated payment
5. **My orders** → open order → **Download receipt PDF** (wait a few seconds if PDFs are still generating)
6. (Caterer must mark order **Completed** before rating.)
7. **Rate this order** on completed order → **My ratings**

### Caterer

1. Sign in as **chef.ankara@catering.local** or **events.istanbul@catering.local**
2. **Dashboard** → **Kitchen orders**
3. For a **Paid** order, choose **Completed** (or **Confirmed** → **Preparing** → **Completed**) → **Save**

### Admin

1. Sign in as **admin@catering.local**
2. **Dashboard** → **Logs** / **All orders**

### Nearby + Google Maps (B Plan)

1. Open **Nearby** (no login required)
2. **Use My Location** → allow browser permission → map embed appears
3. **Search** with coordinates (e.g. Ankara `39.9334`, `32.8597`)
4. Each caterer card: **Open in Google Maps**

**B Plan explanation:** Distance filtering and travel text use the backend `GoogleMapsDistanceService` (fake mode in dev when no API key). Map **visualization** uses free Google Maps **embed** and **search** links in the browser—no Maps JavaScript API key on the frontend.

## Menu images

- Six dishes use local files under `Catering.MvcClient/wwwroot/images/*.jfif`
- Others use Unsplash URLs from seed data
- Cards use `/images/menu-placeholder.jpg` when URL is missing or fails to load

## Database reset

**Usually not required.** Restarting the API re-syncs menu `ImageUrl` values for seeded titles.

Delete `Catering.WebApi/CateringDev.sqlite` only for a **full** reset (all users, orders, carts recreated on next API start).

## Known limitations

- Simulated payment only (no real payment gateway)
- Email uses fake sender in development (`UseFakeEmailSenderForDevelopment`)
- Google Distance Matrix uses fake distances in dev without a `GoogleMaps:ApiKey`
- PDFs generate asynchronously after checkout; downloads may fail for a few seconds until generation finishes
- Cart must contain items from a **single** caterer per checkout
- Ratings only allowed on **Completed** orders (enforced in API and MVC)
- Local menu image paths (`/images/...`) are served by the **MVC** site, not the API

## Project layout

| Project            | Purpose                          |
|--------------------|----------------------------------|
| `Catering.WebApi`  | REST API, EF Core, seed, PDFs    |
| `Catering.MvcClient` | MVC UI, session JWT, static assets |
| `HttpRequests`     | Optional HTTP test file          |
