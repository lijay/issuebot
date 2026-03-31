# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

GitLab AI QA Bot — an ASP.NET Core Web API (.NET 10, C#) that receives GitLab webhooks and automates QA workflows:

1. **State Enforcement (Rule 1):** Intercepts invalid Issue close events. If a Bug issue is closed by someone other than the author without `Status::4-Verified`, the bot reopens it and posts a comment.
2. **AI Spec Review (Rule 2):** On new Issue creation, sends title+description to an LLM to check for reproduction steps, expected results, and actual results. Posts review feedback as a comment if incomplete.

## Build & Run Commands

```bash
dotnet build
dotnet run
dotnet test
dotnet test --filter "FullyQualifiedName~TestClassName.TestMethodName"   # single test
```

## Architecture

- **Framework:** .NET 10 ASP.NET Core Web API (Minimal APIs or Controllers)
- **AI Integration:** Microsoft.SemanticKernel or OpenAI SDK (GPT-4o / Claude 3)
- **GitLab API:** HttpClient + System.Text.Json (or NuGet package)
- **Async Processing:** Webhook endpoint should return quickly; actual processing runs in a `BackgroundService` or `Channel<T>` to avoid GitLab webhook timeouts.
- **DI Required:** All services must use dependency injection.

### Key Endpoint

`POST /api/webhook/gitlab` — receives all GitLab webhook events.

### Critical Safeguards

- **Infinite loop prevention:** Every handler must first check if `user.username` matches the bot's own username (from config). If so, skip immediately — the bot must never react to its own events.
- **Webhook auth:** Validate `X-Gitlab-Token` header against config value via middleware/filter.
- **Retry policy:** All external API calls (GitLab, LLM) need try-catch with retry (e.g., Polly). Log errors with `ILogger`.

## Configuration

Settings live in `appsettings.json`: GitLab token, bot username, LLM API keys/endpoints.
