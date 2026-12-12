# FleetPro · ASP.NET Core application

This is a sanitised snapshot of the QUT team's .NET 8 application. The [public walkthrough](../demo/) runs separately. Use this project to inspect the Razor handlers, freight rules, SQL Server repositories and tests.

> [!NOTE]
> The data shown is provided for demo purposes only and does not come from a production database.

## Run locally

Use the .NET 8 SDK, Docker with Compose, Python 3 and Bash with OpenSSL. Start with a fresh local database. SQL Server uses port 1433. The container uses the SQL Server Developer image and accepts its licence on startup.

From the repository root, run these commands in the same terminal. Keep the generated password for the lifetime of the database volume. If you reopen the shell, restore the same value from your password manager before exporting the connection string again.

```bash
cd src
export MSSQL_SA_PASSWORD="Aa1!$(openssl rand -hex 20)"
export ConnectionStrings__DefaultConnection="Server=127.0.0.1,1433;Database=InterportCargoDb;User Id=sa;Password=$MSSQL_SA_PASSWORD;TrustServerCertificate=True"
export ASPNETCORE_ENVIRONMENT=Development
docker compose up -d
dotnet restore InterportCargo.sln
dotnet test InterportCargo.sln --no-restore
dotnet tool restore
```

Once SQL Server is ready for connections, apply the EF Core migrations and launch the site.

```bash
dotnet ef database update --project InterportCargo.csproj
dotnet run --project InterportCargo.csproj --launch-profile http
```

Open [FleetPro locally](http://localhost:5092/). Register a customer with an email such as customer@example.com and submit a quotation request. The seeded customers have random passwords and exist only to populate staff views.

## Try staff review

In a second terminal, from the repository root, run the local fixture with Python 3.

```bash
python3 -m http.server 5000 --bind 127.0.0.1 --directory src/fixtures
```

Choose staff login. The original HR client calls [the local employee endpoint](http://localhost:5000/api/employees). It matches the email and checks the development key using the existing application logic. Use the exact lowercase spelling below.

| Staff email | Development HR key |
| --- | --- |
| morgan@example.com | `42_morgan@example.com` |
| taylor@example.com | `43_taylor@example.com` |
| jamie@example.com | `44_jamie@example.com` |
| riley@example.com | `45_riley@example.com` |

The [employee fixture](fixtures/api/employees) provides four staff accounts for the demo. Review the request, prepare a quotation and return to the customer account to see the result.

Stop both local servers with Ctrl+C. Run `docker compose down` in `src` to stop SQL Server while keeping its data.

## Scope

Use this configuration on localhost with sample data only. Development mode uses a predictable staff key and local SQL administrator access. The production generator expects a separate 32-byte Base64 key supplied through `Security__EmployeeKeySecret` and an authorised HR endpoint through `External__HRSystemHost`. No company service or credential is included. This is a code sample and has not been certified for production.

The portfolio version replaces configuration values and seed contacts, adds a local employee fixture and session cache, and retains the original HR API logic. Use only the demo keys above as the original service includes invalid keys in exception messages. The [case study](../README.md) describes the team's work and individual contributions.
