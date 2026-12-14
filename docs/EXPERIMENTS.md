# StudySpace - Empirical Evaluation Results

All measurements below were recorded directly on the StudySpace .NET 10 solution using `run-tests.ps1 -IncludeFirefox`, Coverlet (`XPlat Code Coverage`), ReportGenerator (`5.6.3`), and an automated 8-fault seeding script.

## 1. Test Pyramid Distribution & Execution Speed

| Test Layer | Framework / Tools | Test Count | Share | Test Runner Time | End-to-End CLI Time |
|---|---|---:|---:|---:|---:|
| Unit + Domain + Test Doubles & Moq | xUnit 2.9.3 + Moq 4.21.0 | 46 | 70.8% | 75 ms | 5.40 s |
| API Integration | xUnit + `WebApplicationFactory` | 10 | 15.4% | 396 ms | 2.66 s |
| E2E Browser (Chromium) | xUnit + Playwright 1.64.1 | 9 | 13.8% | ~2.0 s | 6.24 s |
| **Total Unique Tests** | **All Layers (Chromium)** | **65** | **100%** | **~2.5 s** | **14.30 s** |
| E2E Cross-Browser (Firefox) | xUnit + Playwright 1.64.1 | 9 | - | ~5.0 s | 8.80 s |

## 2. Code Coverage by Layer and Combined

| Scope | `StudySpace.Core` Line | `StudySpace.Core` Branch | `StudySpace.Web` Line | `StudySpace.Web` Branch |
|---|---:|---:|---:|---:|
| Unit + Domain + Mocks only | 81.9% | **84.1%** | - | - |
| API Integration only | 90.7% | 65.9% | **84.9%** | 66.7% |
| E2E Playwright (Chromium / Firefox) | 90.7% | 67.0% | 75.6% | 66.7% |
| **Combined (All Layers)** | **97.4%** | **93.6%** *(overall)* | **84.8%** | **93.6%** *(overall)* |

Overall merged solution coverage (`ReportGenerator`):
- **Line coverage:** **94.5%** (488 / 516 coverable lines)
- **Branch coverage:** **93.6%** (88 / 94 branches)
- **Method coverage:** **97.9%** (96 / 98 methods)

## 3. Seeded-Fault Detection Matrix (8 Realistic Defects)

Each defect was injected individually into the codebase and checked against all three layers:

| ID | Seeded Defect | Location | Unit / Mock | API Integration | Playwright E2E |
|---|---|---|:---:|:---:|:---:|
| **F1** | `EXAM25` min-hours boundary off-by-one (`<` to `<=`) | `FeeEstimator.cs` | **CAUGHT** | **CAUGHT** | **CAUGHT** |
| **F2** | 24h free-cancel boundary off-by-one (`>=` to `>`) | `ReservationCancellationPolicy.cs` | **CAUGHT** | missed | missed |
| **F3** | Stacking student and voucher discounts instead of max | `FeeEstimator.cs` | **CAUGHT** | missed | missed |
| **F4** | Hourly slot overlap check disabled | `ReservationManager.cs` | **CAUGHT** | **CAUGHT** | **CAUGHT** |
| **F5** | Billing retry removed (`MaxBillingAttempts = 1`) | `ReservationManager.cs` | **CAUGHT** | missed | missed |
| **F6** | Wrong HTTP status (`400` instead of `409 Conflict`) | `Program.cs` | missed | **CAUGHT** | missed |
| **F7** | Frontend clears cancellation confirmation banner | `wwwroot/app.js` | missed | missed | **CAUGHT** |
| **F8** | Frontend skips browser `confirm()` dialog on cancel | `wwwroot/app.js` | missed | missed | **CAUGHT** |
| **Total** | **Faults Detected (out of 8)** | - | **5 / 8 (62.5%)** | **3 / 8 (37.5%)** | **4 / 8 (50.0%)** |

**Combined Multi-Layered Detection Rate:** **8 / 8 (100.0%)**.
