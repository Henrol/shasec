# shasec

## Docker Compose

The base compose file is intended for deployments that use a real SQL Server database:

```powershell
$env:DEFAULT_CONNECTION_STRING="Server=...;Database=Shasec;User Id=...;Password=...;TrustServerCertificate=True"
docker compose up -d --build
```

SQLite is available as an optional override. It adds the `sqlitedata` named volume and stores both `shasec.db` and ASP.NET Data Protection keys under `/app/data`:

```powershell
docker compose -f docker-compose.yml -f docker-compose.sqlite.yml up -d --build
```