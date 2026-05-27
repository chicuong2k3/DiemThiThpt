# DiemThiThpt — Crawl & API Design

## Overview
Hệ thống crawl điểm thi THPT từ vietnamnet.vn, lưu vào PostgreSQL, expose API tra cứu qua FastEndpoints. Chạy trên .NET 10 với Docker Compose.

## Architecture

```
DiemThiThpt/
├── DiemThiThpt.Api/               # FastEndpoints API
├── DiemThiThpt.Core/              # Domain models, interfaces
├── DiemThiThpt.Infrastructure/    # EF Core, repositories, crawl
├── DiemThiThpt.Crawler/           # Background crawl worker
├── docker-compose.yml
└── DiemThiThpt.slnx
```

Layers: FastEndpoints → Service Layer → Repository → EF Core → PostgreSQL

## Data Model

### Province
| Field | Type | Notes |
|---|---|---|
| Code | string PK | 2-digit province code (01-64) |
| Name | string | Province name |

### ExamScore
| Field | Type | Notes |
|---|---|---|
| Sbd | string PK | 8-digit exam ID (province_code + 6 digits) |
| Year | int | Exam year (2021+) |
| ProvinceCode | string FK | Province code |
| ProvinceName | string | Denormalized for query speed |
| Subjects | Jsonb | `[{name, score}]` |
| CreatedAt | DateTime | |
| UpdatedAt | DateTime | |

### CrawlJob
| Field | Type | Notes |
|---|---|---|
| Id | Guid PK | |
| Year | int | Target year |
| ProvinceCode | string | Target province |
| TotalSbd | int | Estimated SBDs to crawl |
| CrawledCount | int | Successfully crawled |
| FailedCount | int | Failed requests |
| Status | string | running/completed/failed |
| StartedAt | DateTime | |
| CompletedAt | DateTime? | |

## Crawl Flow

1. CrawlBackgroundService khởi tạo CrawlJob cho từng province
2. SbdGenerator sinh range SBD: province_code(2) + 000001..999999
3. Chia batch (1000 SBD/batch), crawl parallel (max 10 workers)
4. Mỗi worker gọi GET `{year}/{sbd}.html`, parse HTML bằng HtmlAgilityPack
5. Upsert ExamScore vào DB
6. Skip 404 (SBD không tồn tại)
7. Retry 429/503 với Polly (3 lần, exponential backoff)

### Anti-captcha
- 200-500ms delay giữa requests
- Rotating User-Agent pool
- Proxy rotation fallback (configurable)
- Throw CrawlCaptchaException nếu phát hiện captcha

## FastEndpoints API

| Endpoint | Method | Params | Response |
|---|---|---|---|
| `/api/scores/{sbd}` | GET | — | ExamScore |
| `/api/scores` | GET | year, provinceCode, subject, minScore, page, size | PaginatedResult<ExamScore> |
| `/api/provinces` | GET | — | List<Province> |
| `/api/crawl/start` | POST | year, provinceCode? | CrawlJob |
| `/api/crawl/status/{jobId}` | GET | — | CrawlJob |
| `/api/crawl/stats` | GET | year | CrawlStats |

## Docker
- Service `postgres`: PostgreSQL 16, port 5432
- Service `api`: .NET API, port 5000 (internal), mapped to 8080
- Volume `pgdata` cho persistence
- Health check trên container postgres
