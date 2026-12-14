# StudySpace - Automated Software Testing Project (.NET 10)

[![StudySpace Automated Tests & Coverage](https://github.com/razvan-c28/StudySpace/actions/workflows/ci.yml/badge.svg)](https://github.com/razvan-c28/StudySpace/actions/workflows/ci.yml)

StudySpace is a campus study room reservation web app built with ASP.NET Core Minimal API and plain HTML/CSS/JavaScript. The project demonstrates a four-layer automated testing setup:

1. **Unit & Domain Tests** (`tests/StudySpace.UnitTests`) - Boundary Value Analysis and Equivalence Partitioning for hourly slots, operating hours (08:00-22:00), student/voucher discounts, and 24h cancellation penalties using xUnit.
2. **Test Doubles & Mocking** (`tests/StudySpace.UnitTests`) - Hand-written Stub, Spy, and Fake doubles plus dynamic mocking with Moq (retry logic, call ordering, best-effort email delivery).
3. **API Integration Tests** (`tests/StudySpace.IntegrationTests`) - In-memory HTTP endpoint tests via `WebApplicationFactory<Program>`.
4. **Playwright E2E Tests** (`tests/StudySpace.E2ETests`) - Page Object Model (`StudySpacePage`), auto-waiting assertions, browser `confirm()` dialog handling, network mocking (`Page.RouteAsync`), and cross-browser execution (Chromium and Firefox).

## Running the Web App
```powershell
dotnet run --project src/StudySpace.Web
```

## Running Tests & Coverage
```powershell
dotnet test StudySpace.slnx
powershell -ExecutionPolicy Bypass -File .\run-tests.ps1
powershell -ExecutionPolicy Bypass -File .\run-tests.ps1 -IncludeFirefox
powershell -ExecutionPolicy Bypass -File .\run-tests.ps1 -Headed
```

## Continuous Integration
Push and pull request events trigger `.github/workflows/ci.yml` on GitHub Actions to run all test layers (including Chromium and Firefox E2E tests) and upload an HTML coverage report artifact.

## Empirical Measurements
Timings, per-layer and combined code coverage, and the 8-fault seeded detection results are recorded in [docs/EXPERIMENTS.md](docs/EXPERIMENTS.md).
